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
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Ares.CommonGUI;
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The thumbnail of the image element editor. The test thread is the UI
    /// thread; the tests pump its messages while they wait.
    /// </summary>
    [TestClass]
    public class ImageThumbnailTests
    {
        private const string ImagesDir = @"C:\Images";

        private Form m_Form;
        private ImageThumbnail m_Thumbnail;
        private readonly Dictionary<string, Bitmap> m_Loaded = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private readonly object m_Lock = new object();

        [TestInitialize]
        public void SetUp()
        {
            m_Form = new Form();
            m_Thumbnail = new ImageThumbnail(error => { }, Load);
        }

        [TestCleanup]
        public void TearDown()
        {
            m_Thumbnail.Dispose();
            m_Form.Dispose();
        }

        [TestMethod]
        public void ShowFile_ShowsTheImageFromTheImagesDirectoryFitted()
        {
            CreateViewHandle();

            m_Thumbnail.ShowFile(ImagesDir, @"maps\a.jpg");

            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\maps\a.jpg")), "thumbnail not shown");
            Assert.AreEqual(ImageFitMode.Fit, m_Thumbnail.View.Background.FitMode);
            Assert.AreEqual(0, m_Thumbnail.View.Overlays.Count);
        }

        [TestMethod]
        public void ShowFile_EmptyPath_ShowsNothing()
        {
            CreateViewHandle();
            m_Thumbnail.ShowFile(ImagesDir, "a.jpg");
            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\a.jpg")));

            m_Thumbnail.ShowFile(ImagesDir, String.Empty);

            Assert.IsTrue(PumpUntil(() => m_Thumbnail.View.Background == null), "old thumbnail still shown");
        }

        [TestMethod]
        public void ShowFile_InvalidPath_ShowsNothing()
        {
            CreateViewHandle();
            m_Thumbnail.ShowFile(ImagesDir, "a.jpg");
            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\a.jpg")));

            m_Thumbnail.ShowFile(ImagesDir, "a|b.jpg");

            Assert.IsTrue(PumpUntil(() => m_Thumbnail.View.Background == null), "old thumbnail still shown");
        }

        [TestMethod]
        public void ShowFile_PathOutsideTheImagesDirectory_ShowsNothing()
        {
            CreateViewHandle();
            m_Thumbnail.ShowFile(ImagesDir, "a.jpg");
            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\a.jpg")));

            m_Thumbnail.ShowFile(ImagesDir, @"..\Windows\b.jpg");

            Assert.IsTrue(PumpUntil(() => m_Thumbnail.View.Background == null), "image outside the images directory shown");
        }

        [TestMethod]
        public void ShowFile_BeforeTheViewHasAHandle_ShownOnceItHasOne()
        {
            m_Thumbnail.ShowFile(ImagesDir, "a.jpg");
            Pump(50);

            CreateViewHandle();

            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\a.jpg")), "thumbnail requested before the handle not shown");
        }

        [TestMethod]
        public void ShowImage_Background_UsesTheElementsFitMode()
        {
            CreateViewHandle();
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
            image.FilePath = "a.jpg";
            image.FitMode = ImageFitMode.Fill;

            m_Thumbnail.ShowImage(ImagesDir, image);

            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\a.jpg")), "thumbnail not shown");
            Assert.AreEqual(ImageFitMode.Fill, m_Thumbnail.View.Background.FitMode);
        }

        [TestMethod]
        public void ShowImage_Overlay_ShownAsOverlayWithItsMaximumSize()
        {
            CreateViewHandle();
            m_Thumbnail.ShowFile(ImagesDir, "old.jpg");
            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\old.jpg")));
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
            image.FilePath = "a.jpg";
            image.Layer = ImageLayer.Overlay;
            image.MaximumSizePercent = 40;

            m_Thumbnail.ShowImage(ImagesDir, image);

            Assert.IsTrue(PumpUntil(() => m_Thumbnail.View.Overlays.Count == 1), "overlay not shown");
            Assert.IsNull(m_Thumbnail.View.Background, "background still shown under the overlay");
            Assert.AreEqual(40, m_Thumbnail.View.Overlays[0].MaximumSizePercent);
        }

        [TestMethod]
        public void ShowImage_OverlayWithoutFile_ShowsNothing()
        {
            CreateViewHandle();
            m_Thumbnail.ShowFile(ImagesDir, "old.jpg");
            Assert.IsTrue(PumpUntil(() => Shows(@"C:\Images\old.jpg")));
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
            image.Layer = ImageLayer.Overlay;

            m_Thumbnail.ShowImage(ImagesDir, image);

            Assert.IsTrue(PumpUntil(() => m_Thumbnail.View.Background == null), "old thumbnail still shown");
            Assert.AreEqual(0, m_Thumbnail.View.Overlays.Count);
        }

        [TestMethod]
        public void ShowImage_BackgroundAfterOverlay_OverlayGone()
        {
            CreateViewHandle();
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Map");
            image.FilePath = "a.jpg";
            image.Layer = ImageLayer.Overlay;
            m_Thumbnail.ShowImage(ImagesDir, image);
            Assert.IsTrue(PumpUntil(() => m_Thumbnail.View.Overlays.Count == 1));

            image.Layer = ImageLayer.Background;
            m_Thumbnail.ShowImage(ImagesDir, image);

            Assert.IsTrue(PumpUntil(() => m_Thumbnail.View.Overlays.Count == 0 && m_Thumbnail.View.Background != null), "still shown as overlay");
        }

        private void CreateViewHandle()
        {
            m_Form.Controls.Add(m_Thumbnail.View);
            IntPtr handle = m_Form.Handle;
            handle = m_Thumbnail.View.Handle;
        }

        private bool Shows(string path)
        {
            Bitmap bitmap;
            lock (m_Lock)
            {
                if (!m_Loaded.TryGetValue(path, out bitmap))
                    return false;
            }
            return m_Thumbnail.View.Background != null && ReferenceEquals(m_Thumbnail.View.Background.Bitmap, bitmap);
        }

        private Bitmap Load(string filePath, Size maximumSize, out string errorMessage)
        {
            errorMessage = null;
            Bitmap bitmap = new Bitmap(10, 10);
            lock (m_Lock)
            {
                m_Loaded[filePath] = bitmap;
            }
            return bitmap;
        }

        private static bool PumpUntil(Func<bool> condition)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 3000)
            {
                Application.DoEvents();
                if (condition())
                    return true;
                Thread.Sleep(5);
            }
            return condition();
        }

        private static void Pump(int milliseconds)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < milliseconds)
            {
                Application.DoEvents();
                Thread.Sleep(5);
            }
        }
    }
}
