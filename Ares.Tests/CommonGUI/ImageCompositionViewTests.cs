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
using Ares.CommonGUI;
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// Pixel checks of what the image screen draws (100x50 canvas).
    /// </summary>
    [TestClass]
    public class ImageCompositionViewTests
    {
        private static readonly Size CanvasSize = new Size(100, 50);

        [TestMethod]
        public void Background_Fit_BarsAndCentre()
        {
            using (Bitmap red = Solid(50, 50, Color.Red))
            using (Bitmap canvas = Render(new LoadedImage(red, ImageFitMode.Fit, 80), NoOverlays()))
            {
                AssertColor(Color.Red, canvas, 50, 25);
                AssertColor(Color.Black, canvas, 5, 25);
                AssertColor(Color.Black, canvas, 95, 25);
            }
        }

        [TestMethod]
        public void Overlay_OverBackground()
        {
            // overlay box at 80 %: 80x40, so the square overlay is 40x40 at (30, 5)
            using (Bitmap blue = Solid(10, 10, Color.Blue))
            using (Bitmap red = Solid(10, 10, Color.Red))
            using (Bitmap canvas = Render(new LoadedImage(blue, ImageFitMode.Stretch, 80),
                new List<LoadedImage> { new LoadedImage(red, ImageFitMode.Fit, 80) }))
            {
                AssertColor(Color.Red, canvas, 50, 25);
                AssertColor(Color.Blue, canvas, 5, 25);
                AssertColor(Color.Blue, canvas, 50, 2);
            }
        }

        [TestMethod]
        public void MissingImage_BlackNoThrow()
        {
            using (Bitmap canvas = Render(new LoadedImage(null, ImageFitMode.Fit, 80),
                new List<LoadedImage> { new LoadedImage(null, ImageFitMode.Fit, 80) }))
            {
                AssertColor(Color.Black, canvas, 50, 25);
            }
        }

        [TestMethod]
        public void BrokenBitmap_BlackNoThrow()
        {
            // an exception in OnPaint would make WinForms draw a red cross until restart
            Bitmap broken = Solid(10, 10, Color.Red);
            broken.Dispose();

            using (Bitmap canvas = Render(new LoadedImage(broken, ImageFitMode.Fit, 80), NoOverlays()))
            {
                AssertColor(Color.Black, canvas, 50, 25);
            }
        }

        [TestMethod]
        public void NoBackground_Black()
        {
            using (Bitmap canvas = Render(null, NoOverlays()))
            {
                AssertColor(Color.Black, canvas, 50, 25);
            }
        }

        [TestMethod]
        public void Preview_SquareScreen_DrawnInTheScreenAreaOnly()
        {
            // square screen on the 100x50 canvas: area (25, 0, 50, 50); the
            // filled wide image would reach the canvas edges without clipping
            using (Bitmap red = Solid(40, 10, Color.Red))
            using (Bitmap canvas = new Bitmap(CanvasSize.Width, CanvasSize.Height))
            {
                using (Graphics graphics = Graphics.FromImage(canvas))
                {
                    ImageCompositionView.RenderPreview(graphics, CanvasSize, new Size(100, 100),
                        new LoadedImage(red, ImageFitMode.Fill, 80), NoOverlays());
                }

                AssertColor(Color.Red, canvas, 50, 25);
                AssertColor(Color.Red, canvas, 26, 25);
                AssertColor(ImageCompositionView.OutsideScreenColor, canvas, 10, 25);
                AssertColor(ImageCompositionView.OutsideScreenColor, canvas, 90, 25);
            }
        }

        private static Bitmap Render(LoadedImage background, IList<LoadedImage> overlays)
        {
            Bitmap canvas = new Bitmap(CanvasSize.Width, CanvasSize.Height);
            using (Graphics graphics = Graphics.FromImage(canvas))
            {
                ImageCompositionView.Render(graphics, CanvasSize, background, overlays);
            }
            return canvas;
        }

        private static IList<LoadedImage> NoOverlays()
        {
            return new List<LoadedImage>();
        }

        private static Bitmap Solid(int width, int height, Color color)
        {
            Bitmap bitmap = new Bitmap(width, height);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(color);
            }
            return bitmap;
        }

        private static void AssertColor(Color expected, Bitmap canvas, int x, int y)
        {
            Assert.AreEqual(expected.ToArgb(), canvas.GetPixel(x, y).ToArgb(), "pixel (" + x + ", " + y + ")");
        }
    }
}
