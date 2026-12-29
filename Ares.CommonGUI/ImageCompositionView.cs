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
using System.Runtime.InteropServices;
using Ares.Data;
using Avalonia.Media;
using SkiaSharp;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;
using WriteableBitmap = Avalonia.Media.Imaging.WriteableBitmap;

namespace Ares.CommonGUI
{
    /// <summary>
    /// A decoded image with how to show it. The bitmap is null if the file
    /// couldn't be loaded; such an image is not drawn.
    /// </summary>
    public sealed class LoadedImage
    {
        public LoadedImage(AvaloniaBitmap bitmap, ImageFitMode fitMode, int maximumSizePercent)
        {
            Bitmap = bitmap;
            PixelSize = bitmap != null ? new Size(bitmap.PixelSize.Width, bitmap.PixelSize.Height) : Size.Empty;
            FitMode = fitMode;
            MaximumSizePercent = maximumSizePercent;
        }

        /// <summary>For tests of the placement: a size without a bitmap.</summary>
        internal LoadedImage(Size pixelSize, ImageFitMode fitMode, int maximumSizePercent)
        {
            PixelSize = pixelSize;
            FitMode = fitMode;
            MaximumSizePercent = maximumSizePercent;
        }

        public AvaloniaBitmap Bitmap { get; private set; }
        public Size PixelSize { get; private set; }
        public ImageFitMode FitMode { get; private set; }
        public int MaximumSizePercent { get; private set; }
    }

    /// <summary>An image and where it goes.</summary>
    public sealed class ImageDraw
    {
        public ImageDraw(LoadedImage image, Rectangle place)
        {
            Image = image;
            Place = place;
        }

        public LoadedImage Image { get; private set; }
        public Rectangle Place { get; private set; }
    }

    /// <summary>
    /// What the view draws: the screen area (black; in a preview surrounded by
    /// grey), the images in order, clipped to the screen area.
    /// </summary>
    public sealed class CompositionPlan
    {
        public CompositionPlan(Rectangle screenArea, bool isPreview, IList<ImageDraw> draws)
        {
            ScreenArea = screenArea;
            IsPreview = isPreview;
            Draws = draws;
        }

        public Rectangle ScreenArea { get; private set; }
        public bool IsPreview { get; private set; }
        public IList<ImageDraw> Draws { get; private set; }
    }

    public static class ImageBitmaps
    {
        /// <summary>
        /// Copies a bitmap of the ImageLoader (premultiplied BGRA) into an
        /// Avalonia bitmap. Any thread; the caller owns the result.
        /// </summary>
        public static WriteableBitmap ToAvalonia(SKBitmap bitmap)
        {
            if (bitmap.ColorType != SKColorType.Bgra8888 || bitmap.AlphaType != SKAlphaType.Premul)
                throw new ArgumentException("Premultiplied BGRA expected", "bitmap");
            WriteableBitmap result = new WriteableBitmap(new Avalonia.PixelSize(bitmap.Width, bitmap.Height),
                new Avalonia.Vector(96, 96), Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul);
            using (Avalonia.Platform.ILockedFramebuffer target = result.Lock())
            {
                CopyRows(bitmap.GetPixels(), bitmap.RowBytes, target.Address, target.RowBytes, bitmap.Width * 4, bitmap.Height);
            }
            return result;
        }

        /// <summary>Copies rows of rowLength bytes between buffers with their own row strides.</summary>
        internal static void CopyRows(IntPtr source, int sourceRowBytes, IntPtr target, int targetRowBytes, int rowLength, int rows)
        {
            byte[] row = new byte[rowLength];
            for (int y = 0; y < rows; ++y)
            {
                Marshal.Copy(source + y * sourceRowBytes, row, 0, rowLength);
                Marshal.Copy(row, 0, target + y * targetRowBytes, rowLength);
            }
        }
    }

    /// <summary>
    /// Draws a composition: black, the background, the overlays on top. With a
    /// screen size it is a preview: the screen-shaped centre stands for the screen.
    /// Doesn't own the bitmaps.
    /// </summary>
    public class ImageCompositionView : Avalonia.Controls.Control
    {
        private static readonly IList<LoadedImage> NoOverlays = new List<LoadedImage>().AsReadOnly();

        /// <summary>Colour around the screen area of a preview.</summary>
        public static readonly Avalonia.Media.Color OutsideScreenColor = Colors.DimGray;

        private static readonly IBrush OutsideScreenBrush = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(OutsideScreenColor);

        private Size m_ScreenSize = Size.Empty;

        public ImageCompositionView()
        {
            Overlays = NoOverlays;
            ClipToBounds = true;
            RenderOptions.SetBitmapInterpolationMode(this, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
        }

        public LoadedImage Background { get; private set; }
        public IList<LoadedImage> Overlays { get; private set; }

        /// <summary>
        /// Size of the screen a preview imitates; empty (default) uses the whole
        /// control as the screen.
        /// </summary>
        public Size ScreenSize
        {
            get { return m_ScreenSize; }
            set { m_ScreenSize = value; InvalidateVisual(); }
        }

        /// <summary>
        /// Shows new images (UI thread). The caller keeps the bitmaps alive
        /// until it shows other images.
        /// </summary>
        public void ShowImages(LoadedImage background, IList<LoadedImage> overlays)
        {
            Background = background;
            Overlays = WithoutNulls(overlays).AsReadOnly();
            InvalidateVisual();
        }

        /// <summary>Where the images go; overlays may be null or contain nulls.</summary>
        public static CompositionPlan Plan(Size client, Size screen, LoadedImage background, IList<LoadedImage> overlays)
        {
            bool isPreview = !screen.IsEmpty;
            Rectangle area = isPreview ? ImageLayout.ScreenArea(client, screen) : new Rectangle(Point.Empty, client);
            List<ImageDraw> draws = new List<ImageDraw>();
            if (area.Width <= 0 || area.Height <= 0)
                return new CompositionPlan(area, isPreview, draws);
            if (background != null)
                AddDraw(draws, background, ImageLayout.PlaceBackground(background.PixelSize, area.Size, background.FitMode), area);
            List<LoadedImage> shown = WithoutNulls(overlays);
            List<OverlayImage> placing = new List<OverlayImage>();
            foreach (LoadedImage overlay in shown)
                placing.Add(new OverlayImage(overlay.PixelSize, overlay.MaximumSizePercent));
            IList<Rectangle> places = ImageLayout.PlaceOverlays(placing, area.Size);
            for (int i = 0; i < shown.Count; ++i)
                AddDraw(draws, shown[i], places[i], area);
            return new CompositionPlan(area, isPreview, draws);
        }

        private static List<LoadedImage> WithoutNulls(IList<LoadedImage> images)
        {
            List<LoadedImage> result = new List<LoadedImage>();
            if (images == null)
                return result;
            foreach (LoadedImage image in images)
            {
                if (image != null)
                    result.Add(image);
            }
            return result;
        }

        private static void AddDraw(List<ImageDraw> draws, LoadedImage image, Rectangle placeInArea, Rectangle area)
        {
            // empty: no image (couldn't be loaded) or no room
            if (placeInArea.IsEmpty)
                return;
            placeInArea.Offset(area.Location);
            draws.Add(new ImageDraw(image, placeInArea));
        }

        public override void Render(DrawingContext context)
        {
            Size client = new Size((int)Bounds.Width, (int)Bounds.Height);
            CompositionPlan plan = Plan(client, m_ScreenSize, Background, Overlays);
            Avalonia.Rect wholeControl = new Avalonia.Rect(Bounds.Size);
            if (plan.IsPreview)
                context.FillRectangle(OutsideScreenBrush, wholeControl);
            // full screen: also the fraction of a pixel that the integer plan leaves out
            Avalonia.Rect area = plan.IsPreview ? ToRect(plan.ScreenArea) : wholeControl;
            context.FillRectangle(Brushes.Black, area);
            using (context.PushClip(area))
            {
                foreach (ImageDraw draw in plan.Draws)
                {
                    AvaloniaBitmap bitmap = draw.Image.Bitmap;
                    if (bitmap == null)
                        continue;
                    context.DrawImage(bitmap, ToRect(draw.Place));
                }
            }
        }

        private static Avalonia.Rect ToRect(Rectangle rectangle)
        {
            return new Avalonia.Rect(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
        }
    }
}
