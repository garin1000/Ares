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
using System.IO;
using Ares.Data;
using Ares.Playing;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Shows one image file, fitted, e.g. as a preview in an editor.
    /// UI thread only.
    /// </summary>
    public sealed class ImageThumbnail : IDisposable
    {
        private readonly ImageComposition m_Composition = new ImageComposition();
        private readonly ImageDisplayFanOut m_FanOut;

        public ImageThumbnail(Action<String> reportError)
            : this(reportError, ImageLoader.Load)
        {
        }

        public ImageThumbnail(Action<String> reportError, LoadImage load)
        {
            View = new ImageCompositionView();
            m_FanOut = new ImageDisplayFanOut(View, m_Composition.GetSnapshot, reportError, load);
            m_FanOut.AddView(View);
            // a request made before the view had a handle was lost
            View.HandleCreated += (sender, e) => m_FanOut.CompositionChanged();
        }

        public ImageCompositionView View { get; private set; }

        /// <summary>
        /// Shows the image; an empty or invalid path shows nothing.
        /// </summary>
        public void ShowFile(String imagesDirectory, String relativePath)
        {
            m_Composition.SetBackground(CreateItem(imagesDirectory, relativePath), false, null);
            m_FanOut.CompositionChanged();
        }

        private static ImageItem CreateItem(String imagesDirectory, String relativePath)
        {
            if (String.IsNullOrEmpty(relativePath))
                return null;
            try
            {
                return new ImageItem(Path.Combine(imagesDirectory ?? String.Empty, relativePath), ImageFitMode.Fit, 100);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public void Dispose()
        {
            m_FanOut.Dispose();
        }
    }
}
