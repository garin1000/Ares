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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Ares.CommonGUI
{
    /// <summary>
    /// The borderless full-screen window on the image screen. It doesn't take
    /// the focus when shown, isn't in the taskbar, stays on top, and can't be
    /// closed by the user (only by the host and when the application ends).
    /// </summary>
    public sealed class ImageScreenWindow : Window, IImageScreenWindow
    {
        private readonly Screens m_Screens;

        public ImageScreenWindow()
        {
            WindowDecorations = WindowDecorations.None;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            CanResize = false;
            Background = Brushes.Black;
            Title = "Ares Images";
            WindowStartupLocation = WindowStartupLocation.Manual;
            View = new ImageCompositionView();
            Content = View;
            Closing += (sender, e) =>
            {
                if (!MayClose(e.CloseReason, e.IsProgrammatic))
                    e.Cancel = true;
            };
            m_Screens = Screens;
            if (m_Screens != null)
            {
                m_Screens.Changed += ScreensOfThePlatformChanged;
                Closed += (sender, e) => m_Screens.Changed -= ScreensOfThePlatformChanged;
            }
        }

        private void ScreensOfThePlatformChanged(object sender, EventArgs e)
        {
            ScreensChanged?.Invoke(this, EventArgs.Empty);
        }

        public ImageCompositionView View { get; private set; }

        public event EventHandler ScreensChanged;

        /// <summary>
        /// Alt+F4 or another program must not close the image screen for the
        /// rest of the session; the host's own Close and the end of the
        /// application may.
        /// </summary>
        public static bool MayClose(WindowCloseReason reason, bool isProgrammatic)
        {
            if (isProgrammatic)
                return true;
            return reason != WindowCloseReason.WindowClosing && reason != WindowCloseReason.Undefined;
        }

        public IList<ScreenCandidate> ReadScreens()
        {
            return m_Screens != null ? ScreenCandidate.FromScreens(m_Screens.All) : new List<ScreenCandidate>();
        }

        public void ShowOn(Rectangle screenBounds)
        {
            // full screen applies to the screen the window is on: move it there
            // first, small, so it lies on that screen only whatever the scaling
            WindowState = WindowState.Normal;
            Width = PlacingSize;
            Height = PlacingSize;
            Position = new PixelPoint(screenBounds.X + screenBounds.Width / 2, screenBounds.Y + screenBounds.Height / 2);
            if (!IsVisible)
                Show();
            WindowState = WindowState.FullScreen;
        }

        /// <summary>Size (DIPs) of the window while it's moved to its screen.</summary>
        private const double PlacingSize = 100;

        public void HideWindow()
        {
            Hide();
        }

        public void CloseWindow()
        {
            Close();
        }
    }
}
