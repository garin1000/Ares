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
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Ares.Data;

namespace Ares.CommonGUI
{
    /// <summary>
    /// A decoded image with how to show it. The bitmap is null if the file
    /// couldn't be loaded; such an image is not drawn.
    /// </summary>
    public sealed class LoadedImage
    {
        public LoadedImage(Bitmap bitmap, ImageFitMode fitMode, int maximumSizePercent)
        {
            Bitmap = bitmap;
            FitMode = fitMode;
            MaximumSizePercent = maximumSizePercent;
        }

        public Bitmap Bitmap { get; private set; }
        public ImageFitMode FitMode { get; private set; }
        public int MaximumSizePercent { get; private set; }
    }

    /// <summary>
    /// Draws a composition: black, the background, the overlays on top.
    /// Doesn't own the bitmaps.
    /// </summary>
    public class ImageCompositionView : Control
    {
        private static readonly IList<LoadedImage> NoOverlays = new List<LoadedImage>().AsReadOnly();

        public ImageCompositionView()
        {
            Overlays = NoOverlays;
            BackColor = Color.Black;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public LoadedImage Background { get; private set; }
        public IList<LoadedImage> Overlays { get; private set; }

        /// <summary>
        /// Shows new images (UI thread). The caller keeps the bitmaps alive
        /// until it shows other images.
        /// </summary>
        public void ShowImages(LoadedImage background, IList<LoadedImage> overlays)
        {
            Background = background;
            Overlays = overlays != null ? new List<LoadedImage>(overlays).AsReadOnly() : NoOverlays;
            Invalidate();
        }

        /// <summary>Colour around the screen area of a preview.</summary>
        public static readonly Color OutsideScreenColor = Color.DimGray;

        /// <summary>
        /// Size of the screen a preview imitates; empty (default) uses the whole
        /// control as the screen.
        /// </summary>
        public Size ScreenSize
        {
            get { return m_ScreenSize; }
            set { m_ScreenSize = value; Invalidate(); }
        }

        private Size m_ScreenSize = Size.Empty;

        protected override void OnPaint(PaintEventArgs e)
        {
            if (m_ScreenSize.IsEmpty)
                Render(e.Graphics, ClientSize, Background, Overlays);
            else
                RenderPreview(e.Graphics, ClientSize, m_ScreenSize, Background, Overlays);
        }

        /// <summary>
        /// Renders into the screen-shaped centre of the client area.
        /// </summary>
        public static void RenderPreview(Graphics graphics, Size client, Size screen, LoadedImage background, IList<LoadedImage> overlays)
        {
            graphics.Clear(OutsideScreenColor);
            Rectangle area = ImageLayout.ScreenArea(client, screen);
            if (area.Width <= 0 || area.Height <= 0)
                return;
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SetClip(area);
                graphics.TranslateTransform(area.X, area.Y);
                Render(graphics, area.Size, background, overlays);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        /// <summary>
        /// Never throws for broken images: an exception in OnPaint would make
        /// WinForms draw a red cross instead of the images until restart.
        /// </summary>
        public static void Render(Graphics graphics, Size size, LoadedImage background, IList<LoadedImage> overlays)
        {
            try
            {
                RenderImages(graphics, size, background, overlays);
            }
            catch (ArgumentException)
            {
                graphics.Clear(Color.Black);
            }
            catch (ExternalException)
            {
                graphics.Clear(Color.Black);
            }
            catch (InvalidOperationException)
            {
                graphics.Clear(Color.Black);
            }
            catch (OutOfMemoryException)
            {
                // GDI+ reports many errors this way
                graphics.Clear(Color.Black);
            }
        }

        private static void RenderImages(Graphics graphics, Size size, LoadedImage background, IList<LoadedImage> overlays)
        {
            graphics.Clear(Color.Black);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (background != null && background.Bitmap != null)
            {
                Draw(graphics, background.Bitmap, ImageLayout.PlaceBackground(background.Bitmap.Size, size, background.FitMode));
            }
            List<OverlayImage> placing = new List<OverlayImage>();
            foreach (LoadedImage overlay in overlays)
            {
                placing.Add(new OverlayImage(overlay.Bitmap != null ? overlay.Bitmap.Size : Size.Empty, overlay.MaximumSizePercent));
            }
            IList<Rectangle> places = ImageLayout.PlaceOverlays(placing, size);
            for (int i = 0; i < overlays.Count; ++i)
            {
                if (overlays[i].Bitmap != null)
                    Draw(graphics, overlays[i].Bitmap, places[i]);
            }
        }

        private static void Draw(Graphics graphics, Bitmap bitmap, Rectangle place)
        {
            if (place.IsEmpty)
                return;
            using (ImageAttributes attributes = new ImageAttributes())
            {
                // avoids light seams at the borders when scaling
                attributes.SetWrapMode(WrapMode.TileFlipXY);
                graphics.DrawImage(bitmap, place, 0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel, attributes);
            }
        }
    }
}
