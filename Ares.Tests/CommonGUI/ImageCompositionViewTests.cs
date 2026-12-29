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
using SkiaSharp;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// What the image screen draws where (100x50 control). The plan is pure;
    /// drawing it with Avalonia is checked by hand.
    /// </summary>
    [TestClass]
    public class ImageCompositionViewTests
    {
        private static readonly Size Client = new Size(100, 50);

        [TestMethod]
        public void FullScreen_AreaIsTheWholeControl()
        {
            CompositionPlan plan = ImageCompositionView.Plan(Client, Size.Empty, null, NoOverlays());

            Assert.IsFalse(plan.IsPreview);
            Assert.AreEqual(new Rectangle(0, 0, 100, 50), plan.ScreenArea);
            Assert.AreEqual(0, plan.Draws.Count);
        }

        [TestMethod]
        public void Background_Fit_Centred()
        {
            LoadedImage background = Image(50, 50, ImageFitMode.Fit);

            CompositionPlan plan = ImageCompositionView.Plan(Client, Size.Empty, background, NoOverlays());

            Assert.AreEqual(1, plan.Draws.Count);
            Assert.AreSame(background, plan.Draws[0].Image);
            Assert.AreEqual(new Rectangle(25, 0, 50, 50), plan.Draws[0].Place);
        }

        [TestMethod]
        public void Overlay_DrawnAfterTheBackground()
        {
            // overlay box at 80 %: 80x40, so the square overlay is 40x40 at (30, 5)
            LoadedImage background = Image(10, 10, ImageFitMode.Stretch);
            LoadedImage overlay = Image(10, 10, ImageFitMode.Fit, 80);

            CompositionPlan plan = ImageCompositionView.Plan(Client, Size.Empty, background, new List<LoadedImage> { overlay });

            Assert.AreEqual(2, plan.Draws.Count);
            Assert.AreSame(background, plan.Draws[0].Image);
            Assert.AreEqual(new Rectangle(0, 0, 100, 50), plan.Draws[0].Place);
            Assert.AreSame(overlay, plan.Draws[1].Image);
            Assert.AreEqual(new Rectangle(30, 5, 40, 40), plan.Draws[1].Place);
        }

        [TestMethod]
        public void MissingImages_NotDrawn()
        {
            LoadedImage missing = new LoadedImage(null, ImageFitMode.Fit, 80);

            CompositionPlan plan = ImageCompositionView.Plan(Client, Size.Empty, missing, new List<LoadedImage> { missing });

            Assert.AreEqual(0, plan.Draws.Count);
        }

        [TestMethod]
        public void NoBackground_OnlyOverlays()
        {
            LoadedImage overlay = Image(10, 10, ImageFitMode.Fit, 80);

            CompositionPlan plan = ImageCompositionView.Plan(Client, Size.Empty, null, new List<LoadedImage> { overlay });

            Assert.AreEqual(1, plan.Draws.Count);
            Assert.AreSame(overlay, plan.Draws[0].Image);
        }

        [TestMethod]
        public void Preview_SquareScreen_ScreenAreaInTheMiddle()
        {
            // square screen on the 100x50 control: area (25, 0, 50, 50); the filled
            // wide image reaches beyond it (the drawing clips to the area)
            LoadedImage background = Image(40, 10, ImageFitMode.Fill);

            CompositionPlan plan = ImageCompositionView.Plan(Client, new Size(100, 100), background, NoOverlays());

            Assert.IsTrue(plan.IsPreview);
            Assert.AreEqual(new Rectangle(25, 0, 50, 50), plan.ScreenArea);
            Assert.AreEqual(new Rectangle(-50, 0, 200, 50), plan.Draws[0].Place);
        }

        [TestMethod]
        public void Preview_OverlaysPlacedInTheScreenArea()
        {
            // area 50x50 at (25, 0); overlay box at 80 %: 40x40 at (5, 5) inside it
            LoadedImage overlay = Image(10, 10, ImageFitMode.Fit, 80);

            CompositionPlan plan = ImageCompositionView.Plan(Client, new Size(100, 100), null, new List<LoadedImage> { overlay });

            Assert.AreEqual(new Rectangle(30, 5, 40, 40), plan.Draws[0].Place);
        }

        [TestMethod]
        public void NoRoom_NothingDrawn()
        {
            CompositionPlan plan = ImageCompositionView.Plan(Size.Empty, new Size(100, 100), Image(10, 10, ImageFitMode.Fit),
                new List<LoadedImage> { Image(10, 10, ImageFitMode.Fit, 80) });

            Assert.AreEqual(0, plan.Draws.Count);
        }

        [TestMethod]
        public void NoOverlayList_OnlyTheBackground()
        {
            LoadedImage background = Image(100, 50, ImageFitMode.Fill);

            CompositionPlan plan = ImageCompositionView.Plan(new Size(100, 50), Size.Empty, background, null);

            Assert.AreEqual(1, plan.Draws.Count);
            Assert.AreSame(background, plan.Draws[0].Image);
        }

        [TestMethod]
        public void NullOverlayEntries_Skipped()
        {
            LoadedImage overlay = Image(10, 10, ImageFitMode.Fit, 80);

            CompositionPlan plan = ImageCompositionView.Plan(new Size(100, 50), Size.Empty, null,
                new List<LoadedImage> { null, overlay });

            Assert.AreEqual(1, plan.Draws.Count);
            Assert.AreSame(overlay, plan.Draws[0].Image);
            Assert.AreEqual(new Rectangle(30, 5, 40, 40), plan.Draws[0].Place);
        }

        [TestMethod]
        public void ShowImages_NullOverlayEntriesLeftOut()
        {
            UiTest.Run(() =>
            {
                ImageCompositionView view = new ImageCompositionView();
                LoadedImage overlay = new LoadedImage(null, ImageFitMode.Fit, 80);

                view.ShowImages(null, new List<LoadedImage> { null, overlay, null });

                Assert.AreEqual(1, view.Overlays.Count);
                Assert.AreSame(overlay, view.Overlays[0]);
            });
        }

        [TestMethod]
        public void ToAvalonia_SameSize()
        {
            // the headless platform without Skia doesn't keep a bitmap's pixels: CopyRows is tested on its own
            UiTest.Run(() =>
            {
                using (SKBitmap red = new SKBitmap(new SKImageInfo(4, 2, SKColorType.Bgra8888, SKAlphaType.Premul)))
                {
                    red.Erase(SKColors.Red);

                    using (Avalonia.Media.Imaging.WriteableBitmap converted = ImageBitmaps.ToAvalonia(red))
                    {
                        Assert.AreEqual(new Avalonia.PixelSize(4, 2), converted.PixelSize);
                    }
                }
            });
        }

        [TestMethod]
        public void CopyRows_EachBufferWithItsOwnStride()
        {
            // two rows of 2 bytes; source rows 3 bytes apart, target rows 4 bytes apart
            byte[] source = { 1, 2, 99, 3, 4, 99 };
            byte[] target = new byte[8];
            System.Runtime.InteropServices.GCHandle sourceHandle = System.Runtime.InteropServices.GCHandle.Alloc(source, System.Runtime.InteropServices.GCHandleType.Pinned);
            System.Runtime.InteropServices.GCHandle targetHandle = System.Runtime.InteropServices.GCHandle.Alloc(target, System.Runtime.InteropServices.GCHandleType.Pinned);
            try
            {
                ImageBitmaps.CopyRows(sourceHandle.AddrOfPinnedObject(), 3, targetHandle.AddrOfPinnedObject(), 4, 2, 2);
            }
            finally
            {
                sourceHandle.Free();
                targetHandle.Free();
            }

            CollectionAssert.AreEqual(new byte[] { 1, 2, 0, 0, 3, 4, 0, 0 }, target);
        }

        [TestMethod]
        public void LoadedImage_SizeOfItsBitmap()
        {
            UiTest.Run(() =>
            {
                using (SKBitmap red = new SKBitmap(new SKImageInfo(4, 2, SKColorType.Bgra8888, SKAlphaType.Premul)))
                {
                    LoadedImage image = new LoadedImage(ImageBitmaps.ToAvalonia(red), ImageFitMode.Fit, 80);

                    Assert.AreEqual(new Size(4, 2), image.PixelSize);
                    image.Bitmap.Dispose();
                }
            });
        }

        private static LoadedImage Image(int width, int height, ImageFitMode fitMode, int maximumSizePercent = 100)
        {
            return new LoadedImage(new Size(width, height), fitMode, maximumSizePercent);
        }

        private static IList<LoadedImage> NoOverlays()
        {
            return new List<LoadedImage>();
        }
    }
}
