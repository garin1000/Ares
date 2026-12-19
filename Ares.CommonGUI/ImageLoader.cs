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
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Loads image files for the image screen. The file is read into memory
    /// first, so it is never kept locked. Photos are turned upright by their
    /// EXIF orientation; images larger than the maximum size are scaled down
    /// (never up) as far as they still cover it. Unreadable files give null
    /// and an error message instead of an exception. Can be called on any
    /// thread.
    /// </summary>
    public static class ImageLoader
    {
        private const int ExifOrientationId = 0x0112;

        /// <param name="maximumSize">Size the result must still cover; Size.Empty for no limit.</param>
        public static Bitmap Load(String filePath, Size maximumSize, out String errorMessage)
        {
            errorMessage = null;
            byte[] bytes = ReadFile(filePath, out errorMessage);
            if (bytes == null)
                return null;
            try
            {
                using (MemoryStream stream = new MemoryStream(bytes))
                using (Image image = Image.FromStream(stream))
                {
                    TurnUpright(image);
                    return CopyScaledDown(image, maximumSize);
                }
            }
            catch (ArgumentException)
            {
                errorMessage = Unreadable(filePath);
            }
            catch (OutOfMemoryException)
            {
                // GDI+ reports many invalid images this way
                errorMessage = Unreadable(filePath);
            }
            catch (ExternalException)
            {
                errorMessage = Unreadable(filePath);
            }
            return null;
        }

        private static byte[] ReadFile(String filePath, out String errorMessage)
        {
            errorMessage = null;
            try
            {
                return File.ReadAllBytes(filePath);
            }
            catch (FileNotFoundException)
            {
                errorMessage = String.Format(StringResources.ImageFileNotFound, filePath);
            }
            catch (DirectoryNotFoundException)
            {
                errorMessage = String.Format(StringResources.ImageFileNotFound, filePath);
            }
            catch (IOException)
            {
                errorMessage = Unreadable(filePath);
            }
            catch (UnauthorizedAccessException)
            {
                errorMessage = Unreadable(filePath);
            }
            catch (ArgumentException)
            {
                errorMessage = Unreadable(filePath);
            }
            catch (NotSupportedException)
            {
                errorMessage = Unreadable(filePath);
            }
            return null;
        }

        private static String Unreadable(String filePath)
        {
            return String.Format(StringResources.ImageFileUnreadable, filePath);
        }

        private static void TurnUpright(Image image)
        {
            if (Array.IndexOf(image.PropertyIdList, ExifOrientationId) < 0)
                return;
            PropertyItem orientation = image.GetPropertyItem(ExifOrientationId);
            if (orientation.Value == null || orientation.Value.Length < 2)
                return;
            RotateFlipType rotation = ToRotation(BitConverter.ToUInt16(orientation.Value, 0));
            if (rotation != RotateFlipType.RotateNoneFlipNone)
                image.RotateFlip(rotation);
        }

        private static RotateFlipType ToRotation(int exifOrientation)
        {
            switch (exifOrientation)
            {
                case 2: return RotateFlipType.RotateNoneFlipX;
                case 3: return RotateFlipType.Rotate180FlipNone;
                case 4: return RotateFlipType.Rotate180FlipX;
                case 5: return RotateFlipType.Rotate90FlipX;
                case 6: return RotateFlipType.Rotate90FlipNone;
                case 7: return RotateFlipType.Rotate270FlipX;
                case 8: return RotateFlipType.Rotate270FlipNone;
                default: return RotateFlipType.RotateNoneFlipNone;
            }
        }

        /// <summary>
        /// Draws the image into a new bitmap that doesn't depend on the stream.
        /// For animated GIFs this is the first frame.
        /// </summary>
        private static Bitmap CopyScaledDown(Image image, Size maximumSize)
        {
            Size size = ScaledDownSize(image.Size, maximumSize);
            Bitmap result = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            using (Graphics graphics = Graphics.FromImage(result))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                // avoids light seams at the borders when scaling
                attributes.SetWrapMode(WrapMode.TileFlipXY);
                graphics.DrawImage(image, new Rectangle(0, 0, size.Width, size.Height),
                    0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
            }
            return result;
        }

        private static Size ScaledDownSize(Size imageSize, Size maximumSize)
        {
            if (maximumSize.Width <= 0 || maximumSize.Height <= 0)
                return imageSize;
            // the result still covers the maximum size, so a Fill background isn't enlarged again
            double scale = Math.Max((double)maximumSize.Width / imageSize.Width, (double)maximumSize.Height / imageSize.Height);
            if (scale >= 1.0)
                return imageSize;
            return new Size(Math.Max(1, (int)Math.Round(imageSize.Width * scale)), Math.Max(1, (int)Math.Round(imageSize.Height * scale)));
        }
    }
}
