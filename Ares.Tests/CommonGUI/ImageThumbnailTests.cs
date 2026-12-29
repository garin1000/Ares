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
using System.IO;
using Ares.CommonGUI;
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The thumbnail of the image element editor: one image, shown as the
    /// element would show it.
    /// </summary>
    [TestClass]
    public class ImageThumbnailTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly string ImagesDir = Path.Combine(Root, "Images");

        private UiQueue m_Ui;
        private ImageThumbnail m_Thumbnail;
        private readonly Dictionary<string, AvaloniaBitmap> m_Loaded = new Dictionary<string, AvaloniaBitmap>();
        private readonly object m_Lock = new object();

        private void Run(Action test)
        {
            UiTest.Run(() =>
            {
                m_Ui = new UiQueue();
                m_Thumbnail = new ImageThumbnail(error => { }, m_Ui.Post, Load);
                try
                {
                    test();
                }
                finally
                {
                    m_Thumbnail.Dispose();
                }
            });
        }

        [TestMethod]
        public void ShowFile_ShowsTheImageFromTheImagesDirectoryFitted()
        {
            Run(() =>
            {
                m_Thumbnail.ShowFile(ImagesDir, Path.Combine("maps", "a.jpg"));

                Assert.IsTrue(m_Ui.PumpUntil(() => Shows(Path.Combine(ImagesDir, "maps", "a.jpg"))), "thumbnail not shown");
                Assert.AreEqual(ImageFitMode.Fit, m_Thumbnail.View.Background.FitMode);
                Assert.AreEqual(0, m_Thumbnail.View.Overlays.Count);
            });
        }

        [TestMethod]
        public void ShowFile_EmptyPath_ShowsNothing()
        {
            Run(() =>
            {
                ShowFirst("a.jpg");

                m_Thumbnail.ShowFile(ImagesDir, String.Empty);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Thumbnail.View.Background == null), "old thumbnail still shown");
            });
        }

        [TestMethod]
        public void ShowFile_InvalidPath_ShowsNothing()
        {
            Run(() =>
            {
                ShowFirst("a.jpg");

                m_Thumbnail.ShowFile(ImagesDir, "bad\0name.jpg"); // invalid on every platform

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Thumbnail.View.Background == null), "old thumbnail still shown");
            });
        }

        [TestMethod]
        public void ShowFile_PathOutsideTheImagesDirectory_ShowsNothing()
        {
            Run(() =>
            {
                ShowFirst("a.jpg");

                m_Thumbnail.ShowFile(ImagesDir, Path.Combine("..", "Windows", "b.jpg"));

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Thumbnail.View.Background == null), "image outside the images directory shown");
            });
        }

        [TestMethod]
        public void ShowImage_Background_UsesTheElementsFitMode()
        {
            Run(() =>
            {
                IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
                image.FilePath = "a.jpg";
                image.FitMode = ImageFitMode.Fill;

                m_Thumbnail.ShowImage(ImagesDir, image);

                Assert.IsTrue(m_Ui.PumpUntil(() => Shows(Path.Combine(ImagesDir, "a.jpg"))), "thumbnail not shown");
                Assert.AreEqual(ImageFitMode.Fill, m_Thumbnail.View.Background.FitMode);
            });
        }

        [TestMethod]
        public void ShowImage_Overlay_ShownAsOverlayWithItsMaximumSize()
        {
            Run(() =>
            {
                ShowFirst("old.jpg");
                IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
                image.FilePath = "a.jpg";
                image.Layer = ImageLayer.Overlay;
                image.MaximumSizePercent = 40;

                m_Thumbnail.ShowImage(ImagesDir, image);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Thumbnail.View.Overlays.Count == 1), "overlay not shown");
                Assert.IsNull(m_Thumbnail.View.Background, "background still shown under the overlay");
                Assert.AreEqual(40, m_Thumbnail.View.Overlays[0].MaximumSizePercent);
            });
        }

        [TestMethod]
        public void ShowImage_OverlayWithoutFile_ShowsNothing()
        {
            Run(() =>
            {
                ShowFirst("old.jpg");
                IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
                image.Layer = ImageLayer.Overlay;

                m_Thumbnail.ShowImage(ImagesDir, image);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Thumbnail.View.Background == null), "old thumbnail still shown");
                Assert.AreEqual(0, m_Thumbnail.View.Overlays.Count);
            });
        }

        [TestMethod]
        public void ShowImage_BackgroundAfterOverlay_OverlayGone()
        {
            Run(() =>
            {
                IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
                image.FilePath = "a.jpg";
                image.Layer = ImageLayer.Overlay;
                m_Thumbnail.ShowImage(ImagesDir, image);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Thumbnail.View.Overlays.Count == 1));

                image.Layer = ImageLayer.Background;
                m_Thumbnail.ShowImage(ImagesDir, image);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Thumbnail.View.Overlays.Count == 0 && m_Thumbnail.View.Background != null), "still shown as overlay");
            });
        }

        [TestMethod]
        public void Dispose_ViewEmptied()
        {
            Run(() =>
            {
                ShowFirst("a.jpg");

                m_Thumbnail.Dispose();

                Assert.IsNull(m_Thumbnail.View.Background);
            });
        }

        private void ShowFirst(string relativePath)
        {
            m_Thumbnail.ShowFile(ImagesDir, relativePath);
            Assert.IsTrue(m_Ui.PumpUntil(() => Shows(Path.Combine(ImagesDir, relativePath))), "precondition");
        }

        private bool Shows(string path)
        {
            AvaloniaBitmap bitmap;
            lock (m_Lock)
            {
                if (!m_Loaded.TryGetValue(path, out bitmap))
                    return false;
            }
            return m_Thumbnail.View.Background != null && ReferenceEquals(m_Thumbnail.View.Background.Bitmap, bitmap);
        }

        private AvaloniaBitmap Load(string filePath, Size maximumSize, out string errorMessage)
        {
            errorMessage = null;
            AvaloniaBitmap bitmap = new Avalonia.Media.Imaging.WriteableBitmap(new Avalonia.PixelSize(10, 10), new Avalonia.Vector(96, 96),
                Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul);
            lock (m_Lock)
            {
                m_Loaded[filePath] = bitmap;
            }
            return bitmap;
        }
    }
}
