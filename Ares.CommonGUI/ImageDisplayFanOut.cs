/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, image display implemented by Norbert Langermann

 This file is part of Ares.

 Ares is free software; you can redistribute it and/or modify
 it under the terms of the GNU General Public License as published by
 the Free Software Foundation; either version 2 of the License, or
 (at your option) any later version.

 Ares is distributed in the hope that it will be useful,
 but WITHOUT ANY WARRANTY; without even the implied warranty of
 MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 GNU General Public License for more details.

 You should have received a copy of the GNU General Public License
 along with Ares; if not, write to the Free Software
 Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
 */
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Ares.Playing;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Loads an image file; see ImageLoader.Load.
    /// </summary>
    public delegate Bitmap LoadImage(String filePath, Size maximumSize, out String errorMessage);

    /// <summary>
    /// Connects playback to the image views. A change notification (any
    /// thread) is moved to the UI thread, which pulls the current composition.
    /// Images not loaded yet are decoded on a worker thread; the views switch
    /// only when everything is decoded, so the old picture stays until then.
    /// Bitmaps are handed to the views and disposed only on the UI thread.
    /// Images that stay in the composition, or are still being decoded, are
    /// not loaded again.
    /// The UI control must keep its handle for the fan-out's whole lifetime
    /// (no handle recreation): notifications posted to a control without a
    /// handle are lost.
    /// </summary>
    public sealed class ImageDisplayFanOut : IImageDisplay, IDisposable
    {
        private readonly Control m_UiControl;
        private readonly Func<ImageCompositionSnapshot> m_PullSnapshot;
        private readonly Action<String> m_ReportError;
        private readonly LoadImage m_Load;
        private volatile bool m_Disposed;

        // used on the UI thread only
        private readonly List<ImageCompositionView> m_Views = new List<ImageCompositionView>();
        private readonly Dictionary<String, Bitmap> m_Bitmaps = new Dictionary<String, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<String> m_Decoding = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
        private ImageCompositionSnapshot m_Latest;

        public ImageDisplayFanOut(Control uiControl, Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError)
            : this(uiControl, pullSnapshot, reportError, ImageLoader.Load)
        {
        }

        public ImageDisplayFanOut(Control uiControl, Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError, LoadImage load)
        {
            m_UiControl = uiControl;
            m_PullSnapshot = pullSnapshot;
            m_ReportError = reportError;
            m_Load = load;
        }

        /// <summary>UI thread.</summary>
        public void AddView(ImageCompositionView view)
        {
            m_Views.Add(view);
        }

        /// <summary>Any thread; returns at once.</summary>
        public void CompositionChanged()
        {
            PostToUiThread(Update);
        }

        /// <summary>UI thread. Later notifications are ignored.</summary>
        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            foreach (ImageCompositionView view in m_Views)
                view.ShowImages(null, null);
            DisposeAll(m_Bitmaps.Values);
            m_Bitmaps.Clear();
        }

        private bool PostToUiThread(MethodInvoker action)
        {
            if (m_Disposed || m_UiControl.IsDisposed || !m_UiControl.IsHandleCreated)
                return false;
            try
            {
                m_UiControl.BeginInvoke(action);
                return true;
            }
            catch (InvalidOperationException)
            {
                // the handle was destroyed meanwhile
                return false;
            }
        }

        private void Update()
        {
            if (m_Disposed)
                return;
            m_Latest = m_PullSnapshot();
            List<String> missing = new List<String>();
            foreach (ImageItem item in ItemsOf(m_Latest))
            {
                if (!m_Bitmaps.ContainsKey(item.FilePath) && !m_Decoding.Contains(item.FilePath))
                {
                    m_Decoding.Add(item.FilePath);
                    missing.Add(item.FilePath);
                }
            }
            if (missing.Count > 0)
            {
                Size maximumSize = LargestScreenSize();
                ThreadPool.QueueUserWorkItem(state => Decode(missing, maximumSize));
            }
            ApplyLatestIfLoaded();
        }

        private void Decode(List<String> paths, Size maximumSize)
        {
            Dictionary<String, Bitmap> decoded = new Dictionary<String, Bitmap>(StringComparer.OrdinalIgnoreCase);
            List<String> errors = new List<String>();
            foreach (String path in paths)
            {
                String error = null;
                Bitmap bitmap = null;
                try
                {
                    bitmap = m_Load(path, maximumSize, out error);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                decoded[path] = bitmap;
                if (error != null)
                    errors.Add(error);
            }
            if (!PostToUiThread(() => Decoded(decoded, errors)))
                DisposeAll(decoded.Values);
        }

        /// <summary>
        /// Keeps the results even if the composition changed meanwhile: a newer
        /// composition may need them, and it doesn't decode them a second time.
        /// Results no longer needed are disposed by the next Apply.
        /// </summary>
        private void Decoded(Dictionary<String, Bitmap> decoded, List<String> errors)
        {
            if (m_Disposed)
            {
                DisposeAll(decoded.Values);
                return;
            }
            foreach (KeyValuePair<String, Bitmap> entry in decoded)
            {
                m_Decoding.Remove(entry.Key);
                m_Bitmaps[entry.Key] = entry.Value;
            }
            foreach (String error in errors)
                m_ReportError(error);
            ApplyLatestIfLoaded();
        }

        private void ApplyLatestIfLoaded()
        {
            if (m_Latest == null)
                return;
            foreach (ImageItem item in ItemsOf(m_Latest))
            {
                if (!m_Bitmaps.ContainsKey(item.FilePath))
                    return;
            }
            Apply(m_Latest);
        }

        private void Apply(ImageCompositionSnapshot snapshot)
        {
            LoadedImage background = snapshot.Background != null ? ToLoadedImage(snapshot.Background) : null;
            List<LoadedImage> overlays = new List<LoadedImage>();
            foreach (ImageItem overlay in snapshot.Overlays)
                overlays.Add(ToLoadedImage(overlay));
            foreach (ImageCompositionView view in m_Views)
                view.ShowImages(background, overlays);
            RemoveUnusedBitmaps(snapshot);
        }

        private LoadedImage ToLoadedImage(ImageItem item)
        {
            return new LoadedImage(m_Bitmaps[item.FilePath], item.FitMode, item.MaximumSizePercent);
        }

        private void RemoveUnusedBitmaps(ImageCompositionSnapshot snapshot)
        {
            HashSet<String> used = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
            foreach (ImageItem item in ItemsOf(snapshot))
                used.Add(item.FilePath);
            List<String> unused = new List<String>();
            foreach (String path in m_Bitmaps.Keys)
            {
                if (!used.Contains(path))
                    unused.Add(path);
            }
            foreach (String path in unused)
            {
                if (m_Bitmaps[path] != null)
                    m_Bitmaps[path].Dispose();
                m_Bitmaps.Remove(path);
            }
        }

        /// <summary>
        /// The decode limit. The screen, not the view's current size: a view
        /// that isn't laid out yet or is minimized would give tiny or unlimited
        /// images, and they stay cached for as long as they are shown.
        /// </summary>
        private Size LargestScreenSize()
        {
            Size largest = Size.Empty;
            foreach (ImageCompositionView view in m_Views)
            {
                Size screen = Screen.FromControl(view).Bounds.Size;
                largest = new Size(Math.Max(largest.Width, screen.Width), Math.Max(largest.Height, screen.Height));
            }
            return largest;
        }

        private static IEnumerable<ImageItem> ItemsOf(ImageCompositionSnapshot snapshot)
        {
            if (snapshot.Background != null)
                yield return snapshot.Background;
            foreach (ImageItem overlay in snapshot.Overlays)
                yield return overlay;
        }

        private static void DisposeAll(IEnumerable<Bitmap> bitmaps)
        {
            foreach (Bitmap bitmap in bitmaps)
            {
                if (bitmap != null)
                    bitmap.Dispose();
            }
        }
    }
}
