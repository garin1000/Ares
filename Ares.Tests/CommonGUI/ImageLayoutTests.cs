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
    /// Where images are drawn on a screen. Target 1000x500 throughout, so the
    /// gap between overlays is 20 (2 % of the width).
    /// </summary>
    [TestClass]
    public class ImageLayoutTests
    {
        private static readonly Size Target = new Size(1000, 500);

        [TestMethod]
        public void ScreenArea_SquareClient_ScreenShapedCentred()
        {
            Assert.AreEqual(new Rectangle(0, 87, 400, 225), ImageLayout.ScreenArea(new Size(400, 400), new Size(1920, 1080)));
        }

        [TestMethod]
        public void ScreenArea_WideClient_FullHeightCentred()
        {
            Assert.AreEqual(new Rectangle(222, 0, 356, 200), ImageLayout.ScreenArea(new Size(800, 200), new Size(1920, 1080)));
        }

        [TestMethod]
        public void ScreenArea_UnknownScreen_WholeClient()
        {
            Assert.AreEqual(new Rectangle(0, 0, 400, 300), ImageLayout.ScreenArea(new Size(400, 300), Size.Empty));
        }

        [TestMethod]
        public void Fit_Wide_Letterboxed()
        {
            Rectangle placed = ImageLayout.PlaceBackground(new Size(2000, 500), Target, ImageFitMode.Fit);

            Assert.AreEqual(new Rectangle(0, 125, 1000, 250), placed);
        }

        [TestMethod]
        public void Fit_Tall_Pillarboxed()
        {
            Rectangle placed = ImageLayout.PlaceBackground(new Size(500, 1000), Target, ImageFitMode.Fit);

            Assert.AreEqual(new Rectangle(375, 0, 250, 500), placed);
        }

        [TestMethod]
        public void Fill_CoversCentred()
        {
            Rectangle placed = ImageLayout.PlaceBackground(new Size(2000, 500), Target, ImageFitMode.Fill);

            Assert.AreEqual(new Rectangle(-500, 0, 2000, 500), placed);
        }

        [TestMethod]
        public void Stretch_EqualsTarget()
        {
            Rectangle placed = ImageLayout.PlaceBackground(new Size(300, 900), Target, ImageFitMode.Stretch);

            Assert.AreEqual(new Rectangle(0, 0, 1000, 500), placed);
        }

        [TestMethod]
        public void OneOverlay_LimitedByMaximumHeight_Centred()
        {
            // box 500x250 at 50 %; a 3:2 image is limited by the height
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(new OverlayImage(new Size(600, 400), 50)), Target);

            Assert.AreEqual(1, placed.Count);
            Assert.AreEqual(new Rectangle(312, 125, 375, 250), placed[0]);
        }

        [TestMethod]
        public void OneOverlay_LimitedByMaximumWidth_Centred()
        {
            // box 500x250 at 50 %; a 20:1 panorama is limited by the width, not by its share (1000)
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(new OverlayImage(new Size(2000, 100), 50)), Target);

            Assert.AreEqual(new Rectangle(250, 237, 500, 25), placed[0]);
        }

        [TestMethod]
        public void OneOverlay_SmallImage_EnlargedToItsBox()
        {
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(new OverlayImage(new Size(100, 100), 80)), Target);

            Assert.AreEqual(new Rectangle(300, 50, 400, 400), placed[0]);
        }

        [TestMethod]
        public void TwoOverlays_SideBySide_Centred()
        {
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(Square(), Square()), Target);

            AssertTwoSquaresSideBySide(placed);
        }

        [TestMethod]
        public void ThreeThenTwo_Rearranges()
        {
            // each share is (1000 - 2 * 20) / 3 = 320 wide
            IList<Rectangle> three = ImageLayout.PlaceOverlays(Overlays(Square(), Square(), Square()), Target);

            Assert.AreEqual(new Rectangle(0, 90, 320, 320), three[0]);
            Assert.AreEqual(new Rectangle(340, 90, 320, 320), three[1]);
            Assert.AreEqual(new Rectangle(680, 90, 320, 320), three[2]);

            IList<Rectangle> two = ImageLayout.PlaceOverlays(Overlays(Square(), Square()), Target);

            AssertTwoSquaresSideBySide(two);
        }

        [TestMethod]
        public void ScalesWithTarget()
        {
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(new OverlayImage(new Size(600, 400), 50)), new Size(2000, 1000));

            Assert.AreEqual(new Rectangle(625, 250, 750, 500), placed[0]);
        }

        [TestMethod]
        public void ZeroTarget_Empty()
        {
            Assert.AreEqual(Rectangle.Empty, ImageLayout.PlaceBackground(new Size(600, 400), Size.Empty, ImageFitMode.Fit));
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(Square()), Size.Empty);
            Assert.AreEqual(Rectangle.Empty, placed[0]);
        }

        [TestMethod]
        public void ZeroImage_Empty()
        {
            Assert.AreEqual(Rectangle.Empty, ImageLayout.PlaceBackground(Size.Empty, Target, ImageFitMode.Fit));
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(new OverlayImage(Size.Empty, 80)), Target);
            Assert.AreEqual(Rectangle.Empty, placed[0]);
        }

        [TestMethod]
        public void UnreadableOverlay_TakesNoPlaceInRow()
        {
            // the share is still computed for three (320), but the row holds only two
            IList<Rectangle> placed = ImageLayout.PlaceOverlays(Overlays(Square(), new OverlayImage(Size.Empty, 80), Square()), Target);

            Assert.AreEqual(new Rectangle(170, 90, 320, 320), placed[0]);
            Assert.AreEqual(Rectangle.Empty, placed[1]);
            Assert.AreEqual(new Rectangle(510, 90, 320, 320), placed[2]);
        }

        [TestMethod]
        public void MaximumSizePercent_ClampedTo1To100()
        {
            Assert.AreEqual(100, new OverlayImage(new Size(400, 400), 150).MaximumSizePercent);
            Assert.AreEqual(1, new OverlayImage(new Size(400, 400), 0).MaximumSizePercent);
        }

        [TestMethod]
        public void ManyOverlays_AllPlacedInsideTheTarget()
        {
            // with a fixed gap of 2 % of the width, 52 or more overlays would get no room at all
            List<OverlayImage> overlays = new List<OverlayImage>();
            for (int i = 0; i < 60; ++i)
                overlays.Add(Square());
            Size screen = new Size(1920, 1080);

            IList<Rectangle> placed = ImageLayout.PlaceOverlays(overlays, screen);

            foreach (Rectangle rectangle in placed)
                Assert.IsFalse(rectangle.IsEmpty, "overlay left out");
            Assert.IsTrue(placed[0].Left >= 0);
            Assert.IsTrue(placed[placed.Count - 1].Right <= screen.Width);
        }

        [TestMethod]
        public void NoOverlays_NoRectangles()
        {
            Assert.AreEqual(0, ImageLayout.PlaceOverlays(Overlays(), Target).Count);
        }

        private static void AssertTwoSquaresSideBySide(IList<Rectangle> placed)
        {
            // each share is (1000 - 20) / 2 = 490 wide, 80 % of the height is 400
            Assert.AreEqual(2, placed.Count);
            Assert.AreEqual(new Rectangle(90, 50, 400, 400), placed[0]);
            Assert.AreEqual(new Rectangle(510, 50, 400, 400), placed[1]);
        }

        private static OverlayImage Square()
        {
            return new OverlayImage(new Size(400, 400), 80);
        }

        private static IList<OverlayImage> Overlays(params OverlayImage[] overlays)
        {
            return new List<OverlayImage>(overlays);
        }
    }
}
