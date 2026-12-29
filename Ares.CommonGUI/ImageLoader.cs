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
using System.IO;
using SkiaSharp;

namespace Ares.CommonGUI
{
    /// <summary>
    /// Loads image files for the image screen (SkiaSharp: JPEG, PNG, BMP, WebP,
    /// the first frame of a GIF). The file is read into memory first, so it is
    /// never kept locked. Photos are turned upright by their EXIF orientation;
    /// images larger than the maximum size are scaled down (never up) as far as
    /// they still cover it. The result is premultiplied BGRA, the format of
    /// Avalonia's bitmaps. Unreadable files give null and an error message
    /// instead of an exception. Can be called on any thread.
    /// </summary>
    public static class ImageLoader
    {
        /// <param name="maximumSize">Size the result must still cover; Size.Empty for no limit.</param>
        public static SKBitmap Load(String filePath, Size maximumSize, out String errorMessage)
        {
            byte[] bytes = ReadFile(filePath, out errorMessage);
            if (bytes == null)
                return null;
            using (SKData data = SKData.CreateCopy(bytes))
            using (SKCodec codec = SKCodec.Create(data))
            {
                SKBitmap decoded = codec != null ? Decode(codec) : null;
                if (decoded == null)
                {
                    errorMessage = Unreadable(filePath);
                    return null;
                }
                using (decoded)
                {
                    return DrawUprightScaledDown(decoded, codec.EncodedOrigin, maximumSize);
                }
            }
        }

        private static SKBitmap Decode(SKCodec codec)
        {
            SKImageInfo info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
            SKBitmap bitmap = new SKBitmap(info);
            SKCodecResult result = codec.GetPixels(info, bitmap.GetPixels());
            // a truncated file still shows what could be read
            if (result == SKCodecResult.Success || result == SKCodecResult.IncompleteInput)
                return bitmap;
            bitmap.Dispose();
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

        private static SKBitmap DrawUprightScaledDown(SKBitmap decoded, SKEncodedOrigin origin, Size maximumSize)
        {
            bool swapsSides = origin == SKEncodedOrigin.LeftTop || origin == SKEncodedOrigin.RightTop
                || origin == SKEncodedOrigin.RightBottom || origin == SKEncodedOrigin.LeftBottom;
            Size upright = swapsSides ? new Size(decoded.Height, decoded.Width) : new Size(decoded.Width, decoded.Height);
            Size size = ScaledDownSize(upright, maximumSize);
            SKBitmap result = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            using (SKCanvas canvas = new SKCanvas(result))
            using (SKImage image = SKImage.FromBitmap(decoded))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Scale((float)size.Width / upright.Width, (float)size.Height / upright.Height);
                canvas.Concat(UprightMatrix(origin, decoded.Width, decoded.Height));
                // mipmaps keep strongly reduced photos smooth
                canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            }
            return result;
        }

        /// <summary>
        /// Maps the stored pixels (width x height) onto the upright image.
        /// </summary>
        private static SKMatrix UprightMatrix(SKEncodedOrigin origin, int width, int height)
        {
            // x' = a * x + b * y + c, y' = d * x + e * y + f
            switch (origin)
            {
                case SKEncodedOrigin.TopRight: // mirrored
                    return Matrix(-1, 0, width, 0, 1, 0);
                case SKEncodedOrigin.BottomRight: // rotated by 180 degrees
                    return Matrix(-1, 0, width, 0, -1, height);
                case SKEncodedOrigin.BottomLeft: // mirrored vertically
                    return Matrix(1, 0, 0, 0, -1, height);
                case SKEncodedOrigin.LeftTop: // transposed
                    return Matrix(0, 1, 0, 1, 0, 0);
                case SKEncodedOrigin.RightTop: // turn 90 degrees clockwise to view
                    return Matrix(0, -1, height, 1, 0, 0);
                case SKEncodedOrigin.RightBottom: // transversed
                    return Matrix(0, -1, height, -1, 0, width);
                case SKEncodedOrigin.LeftBottom: // turn 90 degrees counter-clockwise to view
                    return Matrix(0, 1, 0, -1, 0, width);
                default:
                    return SKMatrix.Identity;
            }
        }

        private static SKMatrix Matrix(float a, float b, float c, float d, float e, float f)
        {
            return new SKMatrix(a, b, c, d, e, f, 0, 0, 1);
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
