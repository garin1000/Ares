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
using Ares.Playing;
using SkiaSharp;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Loads an image file into a bitmap the views can draw; null and an
    /// error message if it can't. Called on a worker thread.
    /// </summary>
    public delegate AvaloniaBitmap LoadImage(String filePath, Size maximumSize, out String errorMessage);

    /// <summary>
    /// Connects playback to the image views. A change notification (any
    /// thread) is moved to the UI thread, which pulls the current composition.
    /// Images not loaded yet are decoded on a worker thread, one decode at a
    /// time (a hanging file blocks the next ones); the views switch
    /// only when everything is decoded, so the old picture stays until then.
    /// Bitmaps are handed to the views and disposed only on the UI thread,
    /// after the views got the images that replace them.
    /// Images that stay in the composition, or are still being decoded, are
    /// not loaded again.
    /// </summary>
    public sealed class ImageDisplayFanOut : IImageDisplay, IDisposable
    {
        private static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        private readonly Func<ImageCompositionSnapshot> m_PullSnapshot;
        private readonly Action<String> m_ReportError;
        private readonly Func<Size> m_DecodeLimit;
        private readonly Func<Action, bool> m_PostToUi;
        private readonly LoadImage m_Load;
        private volatile bool m_Disposed;

        // used on the UI thread only
        private readonly List<ImageCompositionView> m_Views = new List<ImageCompositionView>();
        private readonly Dictionary<String, AvaloniaBitmap> m_Bitmaps = new Dictionary<String, AvaloniaBitmap>(PathComparer);
        private readonly HashSet<String> m_Decoding = new HashSet<String>(PathComparer);
        private bool m_DecodeRunning;
        private ImageCompositionSnapshot m_Latest;

        /// <param name="decodeLimit">
        /// size the images are decoded for (UI thread); from the screens, not
        /// from a view, which may not be laid out yet or still be on another screen
        /// </param>
        public ImageDisplayFanOut(Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError, Func<Size> decodeLimit)
            : this(pullSnapshot, reportError, decodeLimit, PostToDispatcher, LoadFile)
        {
        }

        /// <param name="postToUi">runs the action later on the UI thread; false if it can't any more</param>
        public ImageDisplayFanOut(Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError, Func<Size> decodeLimit,
            Func<Action, bool> postToUi, LoadImage load)
        {
            m_PullSnapshot = pullSnapshot;
            m_ReportError = reportError;
            m_DecodeLimit = decodeLimit;
            m_PostToUi = postToUi;
            m_Load = load;
        }

        /// <summary>Loads with the ImageLoader and copies into an Avalonia bitmap.</summary>
        public static AvaloniaBitmap LoadFile(String filePath, Size maximumSize, out String errorMessage)
        {
            using (SKBitmap bitmap = ImageLoader.Load(filePath, maximumSize, out errorMessage))
            {
                return bitmap != null ? ImageBitmaps.ToAvalonia(bitmap) : null;
            }
        }

        internal static bool PostToDispatcher(Action action)
        {
            Ui.Post(action);
            return true;
        }

        /// <summary>UI thread.</summary>
        public void AddView(ImageCompositionView view)
        {
            m_Views.Add(view);
        }

        /// <summary>Any thread; returns at once.</summary>
        public void CompositionChanged()
        {
            if (!m_Disposed)
                TryPostToUi(Guarded(Update));
        }

        /// <summary>Errors in the posted work are reported; they must not reach the dispatcher.</summary>
        private Action Guarded(Action action)
        {
            return () =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Report(String.Format(StringResources.ImageDisplayError, ex.Message));
                }
            };
        }

        private void Report(String error)
        {
            try
            {
                m_ReportError(error);
            }
            catch (Exception)
            {
                // reporting must never end the UI thread's work
            }
        }

        /// <summary>Never throws: the callers are playback and worker threads.</summary>
        private bool TryPostToUi(Action action)
        {
            try
            {
                return m_PostToUi(action);
            }
            catch (Exception)
            {
                // the UI thread is gone (shutdown)
                return false;
            }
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

        private void Update()
        {
            if (m_Disposed)
                return;
            m_Latest = m_PullSnapshot();
            StartDecodeIfNeeded();
            ApplyLatestIfLoaded();
        }

        /// <summary>
        /// One decode at a time, for the latest composition only: quick
        /// switching through big images must not decode them all at once.
        /// </summary>
        private void StartDecodeIfNeeded()
        {
            if (m_DecodeRunning)
                return;
            List<String> missing = new List<String>();
            foreach (ImageItem item in ItemsOf(m_Latest))
            {
                if (!m_Bitmaps.ContainsKey(item.FilePath) && !m_Decoding.Contains(item.FilePath))
                {
                    m_Decoding.Add(item.FilePath);
                    missing.Add(item.FilePath);
                }
            }
            if (missing.Count == 0)
                return;
            m_DecodeRunning = true;
            Size maximumSize = m_DecodeLimit();
            ThreadPool.QueueUserWorkItem(state => Decode(missing, maximumSize));
        }

        private void Decode(List<String> paths, Size maximumSize)
        {
            Dictionary<String, AvaloniaBitmap> decoded = new Dictionary<String, AvaloniaBitmap>(PathComparer);
            List<String> errors = new List<String>();
            foreach (String path in paths)
            {
                String error = null;
                AvaloniaBitmap bitmap = null;
                try
                {
                    bitmap = m_Load(path, maximumSize, out error);
                }
                catch (Exception ex)
                {
                    error = path + ": " + ex.Message;
                }
                decoded[path] = bitmap;
                if (error != null)
                    errors.Add(error);
            }
            if (m_Disposed || !TryPostToUi(Guarded(() => Decoded(decoded, errors))))
                DisposeAll(decoded.Values);
        }

        /// <summary>
        /// Keeps the results even if the composition changed meanwhile: a newer
        /// composition may need them, and it doesn't decode them a second time.
        /// Results no longer needed are disposed by the next Apply.
        /// </summary>
        private void Decoded(Dictionary<String, AvaloniaBitmap> decoded, List<String> errors)
        {
            if (m_Disposed)
            {
                DisposeAll(decoded.Values);
                return;
            }
            foreach (KeyValuePair<String, AvaloniaBitmap> entry in decoded)
            {
                m_Decoding.Remove(entry.Key);
                m_Bitmaps[entry.Key] = entry.Value;
            }
            m_DecodeRunning = false;
            foreach (String error in errors)
                Report(error);
            StartDecodeIfNeeded();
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
            // only now: the views no longer draw the old bitmaps
            RemoveUnusedBitmaps(snapshot);
        }

        private LoadedImage ToLoadedImage(ImageItem item)
        {
            return new LoadedImage(m_Bitmaps[item.FilePath], item.FitMode, item.MaximumSizePercent);
        }

        private void RemoveUnusedBitmaps(ImageCompositionSnapshot snapshot)
        {
            HashSet<String> used = new HashSet<String>(PathComparer);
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

        private static IEnumerable<ImageItem> ItemsOf(ImageCompositionSnapshot snapshot)
        {
            if (snapshot.Background != null)
                yield return snapshot.Background;
            foreach (ImageItem overlay in snapshot.Overlays)
                yield return overlay;
        }

        private static void DisposeAll(IEnumerable<AvaloniaBitmap> bitmaps)
        {
            foreach (AvaloniaBitmap bitmap in bitmaps)
            {
                if (bitmap != null)
                    bitmap.Dispose();
            }
        }
    }
}
