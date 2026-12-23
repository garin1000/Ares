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
using System.Windows.Forms;

namespace Ares.CommonGUI
{
    /// <summary>
    /// A screen as far as the image display is concerned (taken from
    /// System.Windows.Forms.Screen, but independent of it for tests).
    /// </summary>
    public class ScreenCandidate
    {
        public ScreenCandidate(String deviceName, Rectangle bounds, bool isPrimary)
        {
            DeviceName = deviceName;
            Bounds = bounds;
            IsPrimary = isPrimary;
        }

        /// <summary>The screens attached now.</summary>
        public static IList<ScreenCandidate> ReadAttached()
        {
            List<ScreenCandidate> screens = new List<ScreenCandidate>();
            foreach (Screen screen in Screen.AllScreens)
                screens.Add(new ScreenCandidate(screen.DeviceName, screen.Bounds, screen.Primary));
            return screens;
        }

        public String DeviceName { get; private set; }
        public Rectangle Bounds { get; private set; }
        public bool IsPrimary { get; private set; }
    }

    /// <summary>
    /// Chooses the screen for the images (pure). Only the configured screen is
    /// used, and never the primary screen or the excluded one (the screen of a
    /// player's main window): the images must never cover the main screen,
    /// even when a monitor is unplugged.
    /// </summary>
    public static class ScreenSelection
    {
        /// <summary>
        /// The screen a player's window occupies, to exclude it; none while
        /// the window is minimized or hidden (e.g. in the tray).
        /// </summary>
        public static String WindowScreen(bool visible, bool minimized, String deviceName)
        {
            return visible && !minimized ? deviceName : null;
        }

        public static bool IsSelectable(ScreenCandidate screen, String excludedDeviceName)
        {
            return !screen.IsPrimary && !SameDevice(screen.DeviceName, excludedDeviceName);
        }

        /// <returns>The screen to show the images on, or null for none.</returns>
        public static ScreenCandidate Choose(IList<ScreenCandidate> screens, bool enabled, String configuredDeviceName, String excludedDeviceName)
        {
            if (!enabled)
                return null;
            foreach (ScreenCandidate screen in screens)
            {
                if (SameDevice(screen.DeviceName, configuredDeviceName))
                    return IsSelectable(screen, excludedDeviceName) ? screen : null;
            }
            return null;
        }

        /// <summary>
        /// Size of the screen an Editor preview imitates: the configured one if
        /// attached, else the first non-primary screen, else the primary one.
        /// </summary>
        public static Size PreviewSize(IList<ScreenCandidate> screens, String configuredDeviceName)
        {
            ScreenCandidate fallback = null;
            foreach (ScreenCandidate screen in screens)
            {
                if (SameDevice(screen.DeviceName, configuredDeviceName))
                    return screen.Bounds.Size;
                if (fallback == null || (fallback.IsPrimary && !screen.IsPrimary))
                    fallback = screen;
            }
            return fallback != null ? fallback.Bounds.Size : Size.Empty;
        }

        /// <summary>
        /// The size images are decoded for: the largest screen (per axis) that
        /// may show them, so the primary screen doesn't count unless it's the
        /// only one.
        /// </summary>
        public static Size DecodeLimit(IList<ScreenCandidate> screens)
        {
            Size largest = Size.Empty;
            Size largestPrimary = Size.Empty;
            foreach (ScreenCandidate screen in screens)
            {
                if (screen.IsPrimary)
                    largestPrimary = Larger(largestPrimary, screen.Bounds.Size);
                else
                    largest = Larger(largest, screen.Bounds.Size);
            }
            return largest.IsEmpty ? largestPrimary : largest;
        }

        private static Size Larger(Size size, Size otherSize)
        {
            return new Size(Math.Max(size.Width, otherSize.Width), Math.Max(size.Height, otherSize.Height));
        }

        private static bool SameDevice(String deviceName, String otherDeviceName)
        {
            return !String.IsNullOrEmpty(otherDeviceName) && String.Equals(deviceName, otherDeviceName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
