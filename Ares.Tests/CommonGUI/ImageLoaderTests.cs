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

        [TestMethod]
        public void HugeDimensionsInTinyFile_RefusedWithMessage()
        {
            // 270 bytes that claim 65535 x 65535 pixels (17 GB): from someone else's package
            string path = Path.Combine(m_Dir, "bomb.png");
            File.WriteAllBytes(path, MakePngHeader(65535, 65535));
            string error;

            SKBitmap loaded = ImageLoader.Load(path, new Size(1920, 1080), out error);

            Assert.IsNull(loaded);
            StringAssert.Contains(error, "bomb.png");
        }

        [TestMethod]
        public void OverPixelLimit_RefusedWithMessage()
        {
            string path = SaveImage("large.png", 1600, 1200, SKEncodedImageFormat.Png, SKColors.Red);
            string error;

            SKBitmap loaded = ImageLoader.Load(path, new Size(200, 150), 500000, out error);

            Assert.IsNull(loaded);
            StringAssert.Contains(error, "large.png");
            StringAssert.Contains(error, "1600");
        }

        [TestMethod]
        public void LargeJpeg_DecodedSmaller_StaysUnderPixelLimit()
        {
            // JPEG can be decoded at 1/8 of its size: 200 x 150 still covers the limit
            string path = SaveImage("large.jpg", 1600, 1200, SKEncodedImageFormat.Jpeg, SKColors.Red);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, new Size(200, 150), 500000, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(200, loaded.Width);
                Assert.AreEqual(150, loaded.Height);
                Assert.IsTrue(IsReddish(loaded.GetPixel(100, 75)));
            }
        }

        [TestMethod]
        public void TruncatedJpeg_LoadsWhatCanBeRead()
        {
            byte[] jpeg = Encode(400, 300, null, SKEncodedImageFormat.Jpeg, SKColors.Red);
            string path = Path.Combine(m_Dir, "half.jpg");
            File.WriteAllBytes(path, jpeg.AsSpan(0, jpeg.Length / 2).ToArray());
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(400, loaded.Width);
                Assert.AreEqual(300, loaded.Height);
            }
        }

        [TestMethod]
        public void EmptyFile_ReturnsNull()
        {
            string path = Path.Combine(m_Dir, "empty.png");
            File.WriteAllBytes(path, new byte[0]);
            string error;

            Assert.IsNull(ImageLoader.Load(path, NoLimit, out error));
            StringAssert.Contains(error, "empty.png");
        }

        [TestMethod]
        public void Bmp_Loads()
        {
            string path = Path.Combine(m_Dir, "red.bmp");
            File.WriteAllBytes(path, MakeBmp(4, 2, 0xFF, 0x00, 0x00));
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.IsNull(error);
                Assert.AreEqual(4, loaded.Width);
                Assert.AreEqual(2, loaded.Height);
                Assert.AreEqual(SKColors.Red, loaded.GetPixel(1, 1));
            }
        }

        [TestMethod]
        public void ExifRotated180_Upright()
        {
            AssertRedCornerAfterOrientation(3, 48, 32, 40, 24);
        }

        [TestMethod]
        public void ExifMirroredVertically_Upright()
        {
            AssertRedCornerAfterOrientation(4, 48, 32, 8, 24);
        }

        [TestMethod]
        public void ExifRotatedCounterClockwise_Upright()
        {
            AssertRedCornerAfterOrientation(8, 32, 48, 8, 40);
        }

        /// <summary>48x32 JPEG with a red 16x16 top left corner; checks where the corner ends up.</summary>
        private void AssertRedCornerAfterOrientation(ushort orientation, int width, int height, int redX, int redY)
        {
            string path = SaveJpegWithOrientation("oriented.jpg", 48, 32, new SKRect(0, 0, 16, 16), orientation);
            string error;

            using (SKBitmap loaded = ImageLoader.Load(path, NoLimit, out error))
            {
                Assert.AreEqual(width, loaded.Width);
                Assert.AreEqual(height, loaded.Height);
                Assert.IsTrue(IsReddish(loaded.GetPixel(redX, redY)), "red corner not where expected");
                Assert.IsFalse(IsReddish(loaded.GetPixel(width - 1 - redX, height - 1 - redY)));
            }
        }

        /// <summary>A PNG header for an RGB image of the given size with only one row of data.</summary>
        private static byte[] MakePngHeader(int width, int height)
        {
            MemoryStream png = new MemoryStream();
            png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            byte[] header = new byte[13];
            WriteBigEndian(header, 0, width);
            WriteBigEndian(header, 4, height);
            header[8] = 8; // bits per channel
            header[9] = 2; // RGB
            WritePngChunk(png, "IHDR", header);
            MemoryStream compressed = new MemoryStream();
            using (System.IO.Compression.ZLibStream zlib = new System.IO.Compression.ZLibStream(compressed, System.IO.Compression.CompressionLevel.Optimal, true))
            {
                zlib.Write(new byte[1 + 100 * 3]);
            }
            WritePngChunk(png, "IDAT", compressed.ToArray());
            WritePngChunk(png, "IEND", new byte[0]);
            return png.ToArray();
        }

        private static void WritePngChunk(Stream stream, string type, byte[] data)
        {
            byte[] length = new byte[4];
            WriteBigEndian(length, 0, data.Length);
            stream.Write(length);
            byte[] typeAndData = new byte[4 + data.Length];
            for (int i = 0; i < 4; ++i)
                typeAndData[i] = (byte)type[i];
            Array.Copy(data, 0, typeAndData, 4, data.Length);
            stream.Write(typeAndData);
            byte[] crc = new byte[4];
            WriteBigEndian(crc, 0, (int)Crc32(typeAndData));
            stream.Write(crc);
        }

        private static uint Crc32(byte[] data)
        {
            uint crc = 0xFFFFFFFF;
            foreach (byte b in data)
            {
                crc ^= b;
                for (int bit = 0; bit < 8; ++bit)
                    crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
            }
            return ~crc;
        }

        private static void WriteBigEndian(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value >> 24);
            bytes[offset + 1] = (byte)(value >> 16);
            bytes[offset + 2] = (byte)(value >> 8);
            bytes[offset + 3] = (byte)value;
        }

        /// <summary>An uncompressed 24-bit BMP of one colour (width a multiple of 4: no row padding).</summary>
        private static byte[] MakeBmp(int width, int height, byte red, byte green, byte blue)
        {
            int pixelBytes = width * height * 3;
            byte[] bmp = new byte[54 + pixelBytes];
            bmp[0] = (byte)'B';
            bmp[1] = (byte)'M';
            BitConverter.GetBytes(bmp.Length).CopyTo(bmp, 2);
            BitConverter.GetBytes(54).CopyTo(bmp, 10);       // pixel data offset
            BitConverter.GetBytes(40).CopyTo(bmp, 14);       // BITMAPINFOHEADER
            BitConverter.GetBytes(width).CopyTo(bmp, 18);
            BitConverter.GetBytes(height).CopyTo(bmp, 22);
            BitConverter.GetBytes((short)1).CopyTo(bmp, 26); // planes
            BitConverter.GetBytes((short)24).CopyTo(bmp, 28);
            for (int i = 54; i < bmp.Length; i += 3)
            {
                bmp[i] = blue;
                bmp[i + 1] = green;
                bmp[i + 2] = red;
            }
            return bmp;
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
