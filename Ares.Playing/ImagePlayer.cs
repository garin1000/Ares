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
using Ares.Data;

// here because Properties/AssemblyInfo.cs isn't UTF-8 (legacy encoding)
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Ares.Tests")]

namespace Ares.Playing
{
    /// <summary>
    /// Thread-safe owner of the image composition. Lock rules: callers may hold
    /// their own player lock when calling in; this class never calls out while
    /// holding its lock, and the display is only notified, never asked for
    /// anything (it fetches the snapshot later).
    /// </summary>
    class ImagePlayer
    {
        private readonly Object m_Lock = new Object();
        private readonly ImageComposition m_Composition = new ImageComposition();
        private String m_ImagePath = String.Empty;
        private IImageDisplay m_Display;

        public void SetImagePath(String path)
        {
            lock (m_Lock)
            {
                m_ImagePath = path ?? String.Empty;
            }
        }

        public void SetDisplay(IImageDisplay display)
        {
            lock (m_Lock)
            {
                m_Display = display;
            }
        }

        public ImageCompositionSnapshot GetSnapshot()
        {
            lock (m_Lock)
            {
                return m_Composition.GetSnapshot();
            }
        }

        /// <summary>
        /// Shows a background. Errors are reported, never thrown: playback goes on.
        /// Returns the owners of the overlays it hid; the caller stops them, with
        /// no lock held.
        /// </summary>
        public IList<Object> ShowBackground(IImageEffect image, Object owner)
        {
            ImageItem item = CreateItem(image);
            if (item == null)
                return new List<Object>();
            IList<Object> hiddenOwners;
            lock (m_Lock)
            {
                hiddenOwners = m_Composition.SetBackground(item, image.HidesOverlays, owner);
            }
            NotifyDisplay(image.Id);
            return hiddenOwners;
        }

        /// <summary>
        /// Shows the idle image and removes all overlays. Returns their owners;
        /// the caller stops them, with no lock held.
        /// </summary>
        public IList<Object> HideAll()
        {
            IList<Object> owners;
            lock (m_Lock)
            {
                owners = m_Composition.HideAll();
            }
            NotifyDisplay(0);
            return owners;
        }

        /// <summary>
        /// Adds an overlay without notifying the display, so that the owner can
        /// register it under its own lock; returns its handle. Call
        /// NotifyDisplay afterwards, with no lock held.
        /// </summary>
        public int AddOverlay(ImageItem item, Object owner)
        {
            lock (m_Lock)
            {
                return m_Composition.AddOverlay(item, owner);
            }
        }

        /// <summary>
        /// Removes the overlays with the given handles and notifies the display
        /// if any was still shown.
        /// </summary>
        public void RemoveOverlays(IList<int> handles, int elementId)
        {
            if (handles.Count == 0)
                return;
            bool removed;
            lock (m_Lock)
            {
                removed = m_Composition.RemoveOverlays(handles);
            }
            if (removed)
                NotifyDisplay(elementId);
        }

        /// <summary>
        /// Creates the item for an image; on error reports it and returns null.
        /// </summary>
        public ImageItem CreateItem(IImageEffect image)
        {
            String imagePath;
            lock (m_Lock)
            {
                imagePath = m_ImagePath;
            }
            try
            {
                String path = System.IO.Path.Combine(imagePath, image.FilePath ?? String.Empty);
                return new ImageItem(path, image.FitMode, image.MaximumSizePercent);
            }
            catch (ArgumentException ex)
            {
                ErrorHandling.ErrorOccurred(image.Id, ex.Message);
                return null;
            }
        }

        public void NotifyDisplay(int elementId)
        {
            IImageDisplay display;
            lock (m_Lock)
            {
                display = m_Display;
            }
            if (display == null)
                return;
            try
            {
                display.CompositionChanged();
            }
            catch (Exception ex)
            {
                ErrorHandling.ErrorOccurred(elementId, ex.Message);
            }
        }
    }
}
