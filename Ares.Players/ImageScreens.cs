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

namespace Ares.Players
{
    /// <summary>A screen as a player with an image display reports it to the controllers.</summary>
    public sealed class ImageScreenInfo
    {
        public ImageScreenInfo(String id, String name, int width, int height, bool isPrimary, bool isSelectable, bool isSelected)
        {
            Id = id;
            Name = name;
            Width = width;
            Height = height;
            IsPrimary = isPrimary;
            IsSelectable = isSelectable;
            IsSelected = isSelected;
        }

        public String Id { get; private set; }
        public String Name { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool IsPrimary { get; private set; }
        public bool IsSelectable { get; private set; }
        /// <summary>The screen showing the images (also while the display is switched off).</summary>
        public bool IsSelected { get; private set; }
    }

    /// <summary>
    /// The image display of a player as the controllers see it: whether the
    /// images are shown, the chosen screen (maybe not attached now) and the
    /// attached screens. Only a player with an image display reports it.
    /// </summary>
    public sealed class ImageScreens
    {
        public ImageScreens(bool enabled, String screenId, IList<ImageScreenInfo> screens)
        {
            Enabled = enabled;
            ScreenId = screenId;
            Screens = screens;
        }

        public bool Enabled { get; private set; }
        public String ScreenId { get; private set; }
        public IList<ImageScreenInfo> Screens { get; private set; }
    }

    /// <summary>
    /// Implemented additionally by a network client (player host) with an
    /// image display; called on network threads.
    /// </summary>
    public interface IImageControlClient
    {
        /// <summary>Stores the choice (also in the settings) and reports the new state (InformClientOfImages).</summary>
        void SetImageDisplay(bool enabled, String screenId);
        void HideAllImages();
    }
}
