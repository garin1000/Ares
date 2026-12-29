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
    /// they still cover it (JPEG and WebP are decoded smaller right away).
    /// Images that would need more than 100 megapixels when decoded are refused:
    /// the size comes from the file header. The result is premultiplied BGRA, the format of
    /// Avalonia's bitmaps. Unreadable files give null and an error message
    /// instead of an exception. Can be called on any thread.
    /// </summary>
    public static class ImageLoader
    {
        // 400 MB decoded. The size comes from the file header: a tiny file can claim any size.
        private const long MaximumDecodedPixels = 100000000;

        /// <param name="maximumSize">Size the result must still cover; Size.Empty for no limit.</param>
        public static SKBitmap Load(String filePath, Size maximumSize, out String errorMessage)
        {
            return Load(filePath, maximumSize, MaximumDecodedPixels, out errorMessage);
        }

        internal static SKBitmap Load(String filePath, Size maximumSize, long maximumPixels, out String errorMessage)
        {
            byte[] bytes = ReadFile(filePath, out errorMessage);
            if (bytes == null)
                return null;
            try
            {
                using (SKData data = SKData.CreateCopy(bytes))
                using (SKCodec codec = SKCodec.Create(data))
                {
                    if (codec == null)
                    {
                        errorMessage = Unreadable(filePath);
                        return null;
                    }
                    SKSizeI decodeSize = DecodeSize(codec, maximumSize);
                    if ((long)decodeSize.Width * decodeSize.Height > maximumPixels)
                    {
                        errorMessage = String.Format(StringResources.ImageFileTooLarge, filePath, codec.Info.Width, codec.Info.Height);
                        return null;
                    }
                    using (SKBitmap decoded = Decode(codec, decodeSize))
                    {
                        if (decoded == null)
                        {
                            errorMessage = Unreadable(filePath);
                            return null;
                        }
                        return DrawUprightScaledDown(decoded, codec.EncodedOrigin, maximumSize);
                    }
                }
            }
            catch (Exception)
            {
                // SkiaSharp reports pixels it can't allocate as System.Exception
                errorMessage = Unreadable(filePath);
                return null;
            }
        }

        /// <summary>
        /// The size to decode in: smaller than stored if the format allows (JPEG in
        /// eighths, WebP) and the result still covers the maximum size, else the stored size.
        /// </summary>
        private static SKSizeI DecodeSize(SKCodec codec, Size maximumSize)
        {
            SKSizeI full = codec.Info.Size;
            Size stored = new Size(full.Width, full.Height);
            Size upright = Upright(stored, codec.EncodedOrigin);
            Size target = ScaledDownSize(upright, maximumSize);
            if (target == upright)
                return full;
            // swapping the sides back is the same swap
            Size neededStored = Upright(target, codec.EncodedOrigin);
            float scale = Math.Max((float)neededStored.Width / stored.Width, (float)neededStored.Height / stored.Height);
            SKSizeI scaled = codec.GetScaledDimensions(scale);
            if (scaled.Width < neededStored.Width || scaled.Height < neededStored.Height)
                return full;
            return scaled;
        }

        private static bool SwapsSides(SKEncodedOrigin origin)
        {
            return origin == SKEncodedOrigin.LeftTop || origin == SKEncodedOrigin.RightTop
                || origin == SKEncodedOrigin.RightBottom || origin == SKEncodedOrigin.LeftBottom;
        }

        private static Size Upright(Size stored, SKEncodedOrigin origin)
        {
            return SwapsSides(origin) ? new Size(stored.Height, stored.Width) : stored;
        }

        private static SKBitmap Decode(SKCodec codec, SKSizeI size)
        {
            SKImageInfo info = new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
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
            Size upright = Upright(new Size(decoded.Width, decoded.Height), origin);
            Size size = ScaledDownSize(upright, maximumSize);
            SKBitmap result = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            try
            {
                // immutable: the image shares the pixels instead of copying them
                decoded.SetImmutable();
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
            catch (Exception)
            {
                result.Dispose();
                throw;
            }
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
