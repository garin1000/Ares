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
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Ares.Editor
{
    /// <summary>
    /// Icons for image elements, drawn in code (16x16 like the other tree icons).
    /// </summary>
    static class ImageElementIcons
    {
        public static Bitmap Create()
        {
            Bitmap bitmap = new Bitmap(16, 16);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                DrawPicture(graphics);
            }
            return bitmap;
        }

        private static Icon sWindowIcon;

        /// <summary>
        /// Window icon (tab, floating window) of the Image File Explorer, like the
        /// music and sound explorers have. Created once: Icon.FromHandle doesn't
        /// own the handle.
        /// </summary>
        public static Icon WindowIcon
        {
            get
            {
                if (sWindowIcon == null)
                    sWindowIcon = Icon.FromHandle(Create().GetHicon());
                return sWindowIcon;
            }
        }

        /// <summary>
        /// The icon with a link arrow in the lower left corner, like the other link icons.
        /// </summary>
        public static Bitmap CreateReference()
        {
            Bitmap bitmap = new Bitmap(16, 16);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                DrawPicture(graphics);
                DrawLinkArrow(graphics);
            }
            return bitmap;
        }

        private static void DrawPicture(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle frame = new Rectangle(1, 2, 14, 12);
            graphics.FillRectangle(Brushes.LightSkyBlue, frame);
            graphics.FillPolygon(Brushes.ForestGreen, new Point[] {
                new Point(1, 14), new Point(6, 7), new Point(10, 11), new Point(12, 9), new Point(15, 14) });
            graphics.FillEllipse(Brushes.Gold, 10, 3, 4, 4);
            graphics.SmoothingMode = SmoothingMode.None;
            graphics.DrawRectangle(Pens.DimGray, frame);
        }

        private static void DrawLinkArrow(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.None;
            graphics.FillRectangle(Brushes.White, 0, 9, 7, 7);
            graphics.DrawRectangle(Pens.Black, 0, 9, 6, 6);
            graphics.DrawLine(Pens.Blue, 2, 14, 4, 12);
            graphics.FillPolygon(Brushes.Blue, new Point[] { new Point(3, 11), new Point(6, 11), new Point(6, 14) });
        }
    }
}
