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
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.Serialization;
using Ares.CommonGUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// Loading image files for the image screen. Every test works in its own
    /// temp directory.
    /// </summary>
    [TestClass]
    public class ImageLoaderTests
    {
        private static readonly Size NoLimit = Size.Empty;
        private string m_Dir;

        [TestInitialize]
        public void CreateDir()
        {
            m_Dir = Path.Combine(Path.GetTempPath(), "AresImageLoaderTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Dir);
        }

        [TestCleanup]
        public void DeleteDir()
        {
            Directory.Delete(m_Dir, true);
        }

        [TestMethod]
        public void ValidPng_Loads()
        {
            string path = SaveImage("red.png", 40, 20, ImageFormat.Png, Color.Red);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(new Size(40, 20), loaded.Size);
                Assert.AreEqual(Color.Red.ToArgb(), loaded.GetPixel(20, 10).ToArgb());
            }
        }

        [TestMethod]
        public void Large_DownscaledUntilItStillCoversMaximumSize_KeepsAspect()
        {
            // a Fill background must cover the screen, so it must not get smaller than that
            string path = SaveImage("large.png", 800, 200, ImageFormat.Png, Color.Red);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, new Size(100, 100), out error))
            {
                Assert.AreEqual(new Size(400, 100), loaded.Size);
            }
        }

        [TestMethod]
        public void Wide_CoveringMaximumHeightOnly_NotScaled()
        {
            string path = SaveImage("wide.png", 400, 100, ImageFormat.Png, Color.Red);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, new Size(100, 100), out error))
            {
                Assert.AreEqual(new Size(400, 100), loaded.Size);
            }
        }

        [TestMethod]
        public void Small_NotEnlarged()
        {
            string path = SaveImage("small.png", 40, 20, ImageFormat.Png, Color.Red);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, new Size(100, 100), out error))
            {
                Assert.AreEqual(new Size(40, 20), loaded.Size);
            }
        }

        [TestMethod]
        public void Corrupt_ReturnsNull()
        {
            string path = Path.Combine(m_Dir, "corrupt.png");
            File.WriteAllText(path, "this is not an image");
            string error;

            Bitmap loaded = ImageLoader.Load(path, NoLimit, out error);

            Assert.IsNull(loaded);
            StringAssert.Contains(error, "corrupt.png");
        }

        [TestMethod]
        public void Missing_ReturnsNull()
        {
            string error;

            Bitmap loaded = ImageLoader.Load(Path.Combine(m_Dir, "missing.png"), NoLimit, out error);

            Assert.IsNull(loaded);
            StringAssert.Contains(error, "missing.png");
        }

        [TestMethod]
        public void AfterLoad_FileNotLocked()
        {
            string path = SaveImage("red.png", 40, 20, ImageFormat.Png, Color.Red);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                File.Delete(path);

                Assert.IsFalse(File.Exists(path));
                Assert.AreEqual(new Size(40, 20), loaded.Size);
            }
        }

        [TestMethod]
        public void Gif_Loads()
        {
            string path = SaveImage("red.gif", 40, 20, ImageFormat.Gif, Color.Red);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(new Size(40, 20), loaded.Size);
            }
        }

        [TestMethod]
        public void ExifRotated_Upright()
        {
            // left quarter red; EXIF orientation 6 means "rotate 90 degrees clockwise to view"
            string path = Path.Combine(m_Dir, "rotated.jpg");
            using (Bitmap bitmap = new Bitmap(40, 20))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.Clear(Color.White);
                    graphics.FillRectangle(Brushes.Red, 0, 0, 10, 20);
                }
                bitmap.SetPropertyItem(CreateOrientation(6));
                bitmap.Save(path, ImageFormat.Jpeg);
            }
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(new Size(20, 40), loaded.Size);
                Assert.IsTrue(IsReddish(loaded.GetPixel(10, 3)), "the red left edge must be at the top");
                Assert.IsFalse(IsReddish(loaded.GetPixel(10, 36)));
            }
        }

        /// <summary>Guard: transpose, the top left corner stays at the top left.</summary>
        [TestMethod]
        public void ExifTransposed_Upright()
        {
            string path = SaveWithRedTopLeftCorner("transposed.jpg", 5);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(new Size(32, 48), loaded.Size);
                Assert.IsTrue(IsReddish(loaded.GetPixel(8, 8)), "red corner must be at the top left");
                Assert.IsFalse(IsReddish(loaded.GetPixel(24, 40)));
            }
        }

        /// <summary>Guard: transverse, the top left corner goes to the bottom right.</summary>
        [TestMethod]
        public void ExifTransversed_Upright()
        {
            string path = SaveWithRedTopLeftCorner("transversed.jpg", 7);
            string error;

            using (Bitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(new Size(32, 48), loaded.Size);
                Assert.IsTrue(IsReddish(loaded.GetPixel(24, 40)), "red corner must be at the bottom right");
                Assert.IsFalse(IsReddish(loaded.GetPixel(8, 8)));
            }
        }

        /// <summary>48x32 JPEG, white with a red 16x16 corner (aligned to the JPEG blocks).</summary>
        private string SaveWithRedTopLeftCorner(string name, short orientation)
        {
            string path = Path.Combine(m_Dir, name);
            using (Bitmap bitmap = new Bitmap(48, 32))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.Clear(Color.White);
                    graphics.FillRectangle(Brushes.Red, 0, 0, 16, 16);
                }
                bitmap.SetPropertyItem(CreateOrientation(orientation));
                bitmap.Save(path, ImageFormat.Jpeg);
            }
            return path;
        }

        private string SaveImage(string name, int width, int height, ImageFormat format, Color color)
        {
            string path = Path.Combine(m_Dir, name);
            using (Bitmap bitmap = new Bitmap(width, height))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.Clear(color);
                }
                bitmap.Save(path, format);
            }
            return path;
        }

        private static PropertyItem CreateOrientation(short orientation)
        {
            PropertyItem item = (PropertyItem)FormatterServices.GetUninitializedObject(typeof(PropertyItem));
            item.Id = 0x0112;
            item.Type = 3;
            item.Len = 2;
            item.Value = BitConverter.GetBytes(orientation);
            return item;
        }

        private static bool IsReddish(Color color)
        {
            return color.R > 200 && color.G < 80 && color.B < 80;
        }
    }
}
