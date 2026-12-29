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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// Loading image files for the image screen. Every test works in its own
    /// temp directory; the images are made with SkiaSharp.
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
            string path = SaveImage("red.png", 40, 20, SKEncodedImageFormat.Png, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(40, loaded.Width);
                Assert.AreEqual(20, loaded.Height);
                Assert.AreEqual(SKColors.Red, loaded.GetPixel(20, 10));
            }
        }

        [TestMethod]
        public void Result_PremultipliedBgra()
        {
            // the format Avalonia's bitmaps take without conversion
            string path = SaveImage("red.png", 40, 20, SKEncodedImageFormat.Png, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(SKColorType.Bgra8888, loaded.ColorType);
                Assert.AreEqual(SKAlphaType.Premul, loaded.AlphaType);
            }
        }

        [TestMethod]
        public void Large_DownscaledUntilItStillCoversMaximumSize_KeepsAspect()
        {
            // a Fill background must cover the screen, so it must not get smaller than that
            string path = SaveImage("large.png", 800, 200, SKEncodedImageFormat.Png, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, new Size(100, 100), out error))
            {
                Assert.AreEqual(400, loaded.Width);
                Assert.AreEqual(100, loaded.Height);
                Assert.AreEqual(SKColors.Red, loaded.GetPixel(200, 50));
            }
        }

        [TestMethod]
        public void Wide_CoveringMaximumHeightOnly_NotScaled()
        {
            string path = SaveImage("wide.png", 400, 100, SKEncodedImageFormat.Png, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, new Size(100, 100), out error))
            {
                Assert.AreEqual(400, loaded.Width);
                Assert.AreEqual(100, loaded.Height);
            }
        }

        [TestMethod]
        public void Small_NotEnlarged()
        {
            string path = SaveImage("small.png", 40, 20, SKEncodedImageFormat.Png, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, new Size(100, 100), out error))
            {
                Assert.AreEqual(40, loaded.Width);
                Assert.AreEqual(20, loaded.Height);
            }
        }

        [TestMethod]
        public void Corrupt_ReturnsNull()
        {
            string path = Path.Combine(m_Dir, "corrupt.png");
            File.WriteAllText(path, "this is not an image");
            string error;

            SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error);

            Assert.IsNull(loaded);
            StringAssert.Contains(error, "corrupt.png");
        }

        [TestMethod]
        public void Missing_ReturnsNull()
        {
            string error;

            SKBitmap loaded = ImageLoader.Load(Path.Combine(m_Dir, "missing.png"), NoLimit, out error);

            Assert.IsNull(loaded);
            StringAssert.Contains(error, "missing.png");
        }

        [TestMethod]
        public void AfterLoad_FileNotLocked()
        {
            string path = SaveImage("red.png", 40, 20, SKEncodedImageFormat.Png, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                File.Delete(path);

                Assert.IsFalse(File.Exists(path));
                Assert.AreEqual(40, loaded.Width);
            }
        }

        [TestMethod]
        public void Gif_Loads()
        {
            // the smallest GIF: one red pixel (SkiaSharp can't encode GIFs)
            byte[] gif =
            {
                0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00,
                0xFF, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00,
                0x02, 0x02, 0x44, 0x01, 0x00, 0x3B
            };
            string path = Path.Combine(m_Dir, "red.gif");
            File.WriteAllBytes(path, gif);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(1, loaded.Width);
                Assert.AreEqual(SKColors.Red, loaded.GetPixel(0, 0));
            }
        }

        [TestMethod]
        public void WebP_Loads()
        {
            string path = SaveImage("red.webp", 40, 20, SKEncodedImageFormat.Webp, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(40, loaded.Width);
                Assert.IsTrue(IsReddish(loaded.GetPixel(20, 10)));
            }
        }

        [TestMethod]
        public void ExifRotated_Upright()
        {
            // left quarter red; EXIF orientation 6 means "rotate 90 degrees clockwise to view"
            string path = SaveJpegWithOrientation("rotated.jpg", 40, 20, new SKRect(0, 0, 10, 20), 6);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(20, loaded.Width);
                Assert.AreEqual(40, loaded.Height);
                Assert.IsTrue(IsReddish(loaded.GetPixel(10, 3)), "the red left edge must be at the top");
                Assert.IsFalse(IsReddish(loaded.GetPixel(10, 36)));
            }
        }

        [TestMethod]
        public void ExifRotated_ScaledInItsUprightShape()
        {
            // upright 200x800; covering 100x100 needs 100x400
            string path = SaveJpegWithOrientation("rotated.jpg", 800, 200, new SKRect(0, 0, 200, 200), 6);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, new Size(100, 100), out error))
            {
                Assert.AreEqual(100, loaded.Width);
                Assert.AreEqual(400, loaded.Height);
                Assert.IsTrue(IsReddish(loaded.GetPixel(50, 20)), "the red left edge must be at the top");
            }
        }

        /// <summary>Guard: transpose, the top left corner stays at the top left.</summary>
        [TestMethod]
        public void ExifTransposed_Upright()
        {
            string path = SaveJpegWithOrientation("transposed.jpg", 48, 32, new SKRect(0, 0, 16, 16), 5);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(32, loaded.Width);
                Assert.AreEqual(48, loaded.Height);
                Assert.IsTrue(IsReddish(loaded.GetPixel(8, 8)), "red corner must be at the top left");
                Assert.IsFalse(IsReddish(loaded.GetPixel(24, 40)));
            }
        }

        /// <summary>Guard: transverse, the top left corner goes to the bottom right.</summary>
        [TestMethod]
        public void ExifTransversed_Upright()
        {
            string path = SaveJpegWithOrientation("transversed.jpg", 48, 32, new SKRect(0, 0, 16, 16), 7);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(32, loaded.Width);
                Assert.AreEqual(48, loaded.Height);
                Assert.IsTrue(IsReddish(loaded.GetPixel(24, 40)), "red corner must be at the bottom right");
                Assert.IsFalse(IsReddish(loaded.GetPixel(8, 8)));
            }
        }

        /// <summary>Guard: mirrored, the top left corner goes to the top right.</summary>
        [TestMethod]
        public void ExifMirrored_Upright()
        {
            string path = SaveJpegWithOrientation("mirrored.jpg", 48, 32, new SKRect(0, 0, 16, 16), 2);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(48, loaded.Width);
                Assert.IsTrue(IsReddish(loaded.GetPixel(40, 8)), "red corner must be at the top right");
                Assert.IsFalse(IsReddish(loaded.GetPixel(8, 8)));
            }
        }

        private string SaveImage(string name, int width, int height, SKEncodedImageFormat format, SKColor color)
        {
            string path = Path.Combine(m_Dir, name);
            File.WriteAllBytes(path, Encode(width, height, null, format, color));
            return path;
        }

        /// <summary>
        /// A white JPEG with a red rectangle and the given EXIF orientation
        /// (an APP1 segment inserted after the start marker).
        /// </summary>
        private string SaveJpegWithOrientation(string name, int width, int height, SKRect red, ushort orientation)
        {
            byte[] jpeg = Encode(width, height, red, SKEncodedImageFormat.Jpeg, SKColors.White);
            List<byte> bytes = new List<byte>();
            bytes.AddRange(new byte[] { jpeg[0], jpeg[1] }); // SOI
            bytes.AddRange(ExifSegment(orientation));
            for (int i = 2; i < jpeg.Length; ++i)
                bytes.Add(jpeg[i]);
            string path = Path.Combine(m_Dir, name);
            File.WriteAllBytes(path, bytes.ToArray());
            return path;
        }

        private static byte[] Encode(int width, int height, SKRect? red, SKEncodedImageFormat format, SKColor background)
        {
            using (SKBitmap bitmap = new SKBitmap(width, height))
            {
                using (SKCanvas canvas = new SKCanvas(bitmap))
                using (SKPaint paint = new SKPaint { Color = SKColors.Red })
                {
                    canvas.Clear(background);
                    if (red.HasValue)
                        canvas.DrawRect(red.Value, paint);
                }
                using (SKData data = bitmap.Encode(format, 100))
                {
                    return data.ToArray();
                }
            }
        }

        /// <summary>APP1 "Exif" with a big-endian TIFF header and one entry: orientation.</summary>
        private static byte[] ExifSegment(ushort orientation)
        {
            byte[] payload =
            {
                0x45, 0x78, 0x69, 0x66, 0x00, 0x00,             // "Exif\0\0"
                0x4D, 0x4D, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08, // "MM", 42, first IFD at 8
                0x00, 0x01,                                     // one entry
                0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, // orientation, SHORT, count 1
                (byte)(orientation >> 8), (byte)orientation, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00                          // no next IFD
            };
            int length = payload.Length + 2;
            List<byte> segment = new List<byte> { 0xFF, 0xE1, (byte)(length >> 8), (byte)length };
            segment.AddRange(payload);
            return segment.ToArray();
        }

        private static bool IsReddish(SKColor color)
        {
            return color.Red > 200 && color.Green < 80 && color.Blue < 80;
        }
    }
}
