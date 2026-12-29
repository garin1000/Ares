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
using Ares.Data;

namespace Ares.CommonGUI
{
    /// <summary>
    /// An overlay to be placed: the size of its image and its maximum size in
    /// percent of the screen's width and height.
    /// </summary>
    public class OverlayImage
    {
        public OverlayImage(Size imageSize, int maximumSizePercent)
        {
            ImageSize = imageSize;
            MaximumSizePercent = Math.Clamp(maximumSizePercent, 1, 100);
        }

        public Size ImageSize { get; private set; }
        public int MaximumSizePercent { get; private set; }
    }

    /// <summary>
    /// Where the images of a composition are drawn on a screen (pure, no drawing).
    /// Overlays sit side by side in their order, centred as a row and vertically,
    /// with a gap of 2 % of the width (less for many overlays). Each gets an equal
    /// share of the width (unreadable ones too, so the others keep their size) and
    /// fits, aspect kept, into a box of its maximum size in percent of the
    /// screen's width and height. Empty sizes (no screen, unreadable image)
    /// give empty rectangles.
    /// </summary>
    public static class ImageLayout
    {
        private const int GapDivisor = 50;

        public static Rectangle PlaceBackground(Size imageSize, Size target, ImageFitMode fitMode)
        {
            if (IsEmpty(imageSize) || IsEmpty(target))
                return Rectangle.Empty;
            if (fitMode == ImageFitMode.Stretch)
                return new Rectangle(Point.Empty, target);
            double scaleX = (double)target.Width / imageSize.Width;
            double scaleY = (double)target.Height / imageSize.Height;
            double scale = fitMode == ImageFitMode.Fill ? Math.Max(scaleX, scaleY) : Math.Min(scaleX, scaleY);
            Size size = Scale(imageSize, scale);
            return new Rectangle((target.Width - size.Width) / 2, (target.Height - size.Height) / 2, size.Width, size.Height);
        }

        /// <summary>
        /// The part of a preview's client area that stands for the screen:
        /// screen-shaped and centred, or the whole client if the screen is unknown.
        /// </summary>
        public static Rectangle ScreenArea(Size client, Size screen)
        {
            if (IsEmpty(screen))
                return new Rectangle(Point.Empty, client);
            return PlaceBackground(screen, client, ImageFitMode.Fit);
        }

        public static IList<Rectangle> PlaceOverlays(IList<OverlayImage> overlays, Size target)
        {
            List<Rectangle> result = new List<Rectangle>();
            if (overlays.Count == 0)
                return result;
            // the gaps take at most a quarter of the width, so many overlays still get room
            int gap = Math.Min(target.Width / GapDivisor, target.Width / (4 * overlays.Count));
            int share = (target.Width - gap * (overlays.Count - 1)) / overlays.Count;
            List<Size> sizes = new List<Size>();
            int rowWidth = 0;
            foreach (OverlayImage overlay in overlays)
            {
                Size size = OverlaySize(overlay, share, target);
                sizes.Add(size);
                if (!IsEmpty(size))
                    rowWidth += (rowWidth > 0 ? gap : 0) + size.Width;
            }
            int x = (target.Width - rowWidth) / 2;
            foreach (Size size in sizes)
            {
                if (IsEmpty(size))
                {
                    result.Add(Rectangle.Empty);
                    continue;
                }
                result.Add(new Rectangle(x, (target.Height - size.Height) / 2, size.Width, size.Height));
                x += size.Width + gap;
            }
            return result;
        }

        private static Size OverlaySize(OverlayImage overlay, int share, Size target)
        {
            Size box = new Size(Math.Min(share, target.Width * overlay.MaximumSizePercent / 100),
                target.Height * overlay.MaximumSizePercent / 100);
            if (IsEmpty(overlay.ImageSize) || IsEmpty(box))
                return Size.Empty;
            double scale = Math.Min((double)box.Width / overlay.ImageSize.Width, (double)box.Height / overlay.ImageSize.Height);
            return Scale(overlay.ImageSize, scale);
        }

        private static Size Scale(Size size, double scale)
        {
            return new Size((int)Math.Round(size.Width * scale), (int)Math.Round(size.Height * scale));
        }

        private static bool IsEmpty(Size size)
        {
            return size.Width <= 0 || size.Height <= 0;
        }
    }
}
