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

namespace Ares.Playing
{
    /// <summary>
    /// An image to show: absolute file path and how to fit it.
    /// </summary>
    public sealed class ImageItem
    {
        public ImageItem(String filePath, ImageFitMode fitMode, int maximumSizePercent)
        {
            FilePath = filePath;
            FitMode = fitMode;
            MaximumSizePercent = maximumSizePercent;
        }

        public String FilePath { get; private set; }
        public ImageFitMode FitMode { get; private set; }
        public int MaximumSizePercent { get; private set; }
    }

    /// <summary>
    /// What the image screen shows at one moment. Never changes after creation.
    /// </summary>
    public sealed class ImageCompositionSnapshot
    {
        internal ImageCompositionSnapshot(ImageItem background, IList<ImageItem> overlays)
        {
            Background = background;
            Overlays = overlays;
        }

        /// <summary>
        /// The background image, or null for a black screen.
        /// </summary>
        public ImageItem Background { get; private set; }

        /// <summary>
        /// The overlays in the order they appeared.
        /// </summary>
        public IList<ImageItem> Overlays { get; private set; }
    }

    /// <summary>
    /// Current background and overlays of the image screen. Not thread-safe;
    /// the caller locks. Owners are the players that showed the overlays.
    /// </summary>
    public class ImageComposition
    {
        private class Overlay
        {
            public int Handle;
            public ImageItem Item;
            public Object Owner;
        }

        private ImageItem m_IdleImage;
        private ImageItem m_Background;
        private bool m_ShowingIdleImage = true;
        private readonly List<Overlay> m_Overlays = new List<Overlay>();
        private int m_NextHandle = 1;

        public ImageCompositionSnapshot GetSnapshot()
        {
            List<ImageItem> overlays = new List<ImageItem>();
            foreach (Overlay overlay in m_Overlays)
            {
                overlays.Add(overlay.Item);
            }
            return new ImageCompositionSnapshot(m_Background, overlays.AsReadOnly());
        }

        /// <summary>
        /// New project: shows the idle image, no overlays.
        /// </summary>
        public void Reset(ImageItem idleImage)
        {
            m_IdleImage = idleImage;
            ShowIdleImage();
            m_Overlays.Clear();
        }

        /// <summary>
        /// Changes the idle image; the screen changes only if it shows the idle image.
        /// </summary>
        public void SetIdleImage(ImageItem idleImage)
        {
            m_IdleImage = idleImage;
            if (m_ShowingIdleImage)
            {
                ShowIdleImage();
            }
        }

        /// <summary>
        /// Replaces the background. With hideOverlays, removes all overlays except
        /// those of exceptOwner and returns their owners, which the caller stops.
        /// </summary>
        public IList<Object> SetBackground(ImageItem background, bool hideOverlays, Object exceptOwner)
        {
            m_Background = background;
            m_ShowingIdleImage = false;
            if (!hideOverlays)
            {
                return new List<Object>();
            }
            return RemoveOverlaysOfOwners(owner => !Object.ReferenceEquals(owner, exceptOwner));
        }

        /// <summary>
        /// Adds an overlay after the existing ones; returns its handle.
        /// </summary>
        public int AddOverlay(ImageItem overlay, Object owner)
        {
            if (owner == null)
                throw new ArgumentNullException("owner");
            int handle = m_NextHandle++;
            m_Overlays.Add(new Overlay { Handle = handle, Item = overlay, Owner = owner });
            return handle;
        }

        /// <summary>
        /// Removes the overlays with the given handles; returns whether any was there.
        /// </summary>
        public bool RemoveOverlays(IEnumerable<int> handles)
        {
            HashSet<int> toRemove = new HashSet<int>(handles);
            return m_Overlays.RemoveAll(overlay => toRemove.Contains(overlay.Handle)) > 0;
        }

        /// <summary>
        /// Shows the idle image, removes all overlays and returns their owners,
        /// which the caller stops.
        /// </summary>
        public IList<Object> HideAll()
        {
            ShowIdleImage();
            return RemoveAllOverlays();
        }

        /// <summary>
        /// Removes all overlays, keeps the background; returns the overlays'
        /// owners, which the caller stops.
        /// </summary>
        public IList<Object> RemoveAllOverlays()
        {
            return RemoveOverlaysOfOwners(owner => true);
        }

        private void ShowIdleImage()
        {
            m_Background = m_IdleImage;
            m_ShowingIdleImage = true;
        }

        /// <summary>
        /// Owners are compared by reference: they are players, not values.
        /// </summary>
        private IList<Object> RemoveOverlaysOfOwners(Predicate<Object> isAffected)
        {
            List<Object> owners = new List<Object>();
            foreach (Overlay overlay in m_Overlays)
            {
                if (isAffected(overlay.Owner) && !ContainsOwner(owners, overlay.Owner))
                {
                    owners.Add(overlay.Owner);
                }
            }
            m_Overlays.RemoveAll(overlay => ContainsOwner(owners, overlay.Owner));
            return owners;
        }

        private static bool ContainsOwner(List<Object> owners, Object owner)
        {
            return owners.Exists(candidate => Object.ReferenceEquals(candidate, owner));
        }
    }
}
