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
using System.Globalization;

namespace Ares.CommonGUI
{
    /// <summary>
    /// A screen as far as the image display is concerned (taken from
    /// Avalonia's screens, but independent of them for tests).
    /// </summary>
    public class ScreenCandidate
    {
        public ScreenCandidate(String name, Rectangle bounds, bool isPrimary)
        {
            Name = name ?? String.Empty;
            Bounds = bounds;
            IsPrimary = isPrimary;
        }

        /// <summary>The screens of Avalonia's screen list (bounds in pixels), one of them primary.</summary>
        public static IList<ScreenCandidate> FromScreens(IEnumerable<Avalonia.Platform.Screen> screens)
        {
            List<ScreenCandidate> result = new List<ScreenCandidate>();
            foreach (Avalonia.Platform.Screen screen in screens)
                result.Add(FromScreen(screen));
            return WithPrimary(result);
        }

        public static ScreenCandidate FromScreen(Avalonia.Platform.Screen screen)
        {
            Avalonia.PixelRect bounds = screen.Bounds;
            return new ScreenCandidate(screen.DisplayName, new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height), screen.IsPrimary);
        }

        /// <summary>The name the system gives the screen (often the monitor's model; may be empty).</summary>
        public String Name { get; private set; }
        public Rectangle Bounds { get; private set; }
        public bool IsPrimary { get; private set; }

        /// <summary>
        /// What the settings store: name and bounds, because two monitors of
        /// the same model have the same name.
        /// </summary>
        public String Id
        {
            get
            {
                return String.Format(CultureInfo.InvariantCulture, "{0}|{1},{2},{3}x{4}",
                    Name, Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height);
            }
        }

        /// <summary>
        /// The screens with one of them primary: if the system reports none (e.g. X11
        /// without a primary output), the screen at (0,0) or else the first one counts
        /// as primary, so the main screen is never chosen for the images.
        /// </summary>
        public static IList<ScreenCandidate> WithPrimary(IList<ScreenCandidate> screens)
        {
            if (screens.Count == 0)
                return screens;
            foreach (ScreenCandidate screen in screens)
            {
                if (screen.IsPrimary)
                    return screens;
            }
            int primaryIndex = 0;
            for (int i = 0; i < screens.Count; ++i)
            {
                if (screens[i].Bounds.Contains(0, 0))
                {
                    primaryIndex = i;
                    break;
                }
            }
            List<ScreenCandidate> result = new List<ScreenCandidate>(screens);
            ScreenCandidate primary = screens[primaryIndex];
            result[primaryIndex] = new ScreenCandidate(primary.Name, primary.Bounds, true);
            return result;
        }

        private String SizeSuffix
        {
            get { return String.Format(CultureInfo.InvariantCulture, ",{0}x{1}", Bounds.Width, Bounds.Height); }
        }

        /// <summary>
        /// True if the id stands for a screen of this name and size (at any position).
        /// </summary>
        internal bool HasNameAndSizeOf(String id)
        {
            return String.Equals(Name, NameOfId(id), StringComparison.OrdinalIgnoreCase)
                && id.EndsWith(SizeSuffix, StringComparison.OrdinalIgnoreCase);
        }

        internal static String NameOfId(String id)
        {
            int separator = id.LastIndexOf('|');
            return separator >= 0 ? id.Substring(0, separator) : id;
        }
    }

    /// <summary>
    /// Chooses the screen for the images (pure). Only the configured screen is
    /// used, and never the primary screen or the excluded one (the screen of a
    /// player's main window): the images must never cover the main screen,
    /// even when a monitor is unplugged. The configured screen is the one with
    /// the stored name and bounds; after the screens were rearranged, the only
    /// one with the stored name and size.
    /// </summary>
    public static class ScreenSelection
    {
        /// <summary>
        /// The screen a player's window occupies, to exclude it; none while
        /// the window is minimized or hidden (e.g. in the tray).
        /// </summary>
        public static String WindowScreen(bool visible, bool minimized, String screenId)
        {
            return visible && !minimized ? screenId : null;
        }

        public static bool IsSelectable(ScreenCandidate screen, String excludedScreenId)
        {
            return !screen.IsPrimary && !SameText(screen.Id, excludedScreenId);
        }

        /// <returns>The screen to show the images on, or null for none.</returns>
        public static ScreenCandidate Choose(IList<ScreenCandidate> screens, bool enabled, String configuredScreenId, String excludedScreenId)
        {
            if (!enabled)
                return null;
            ScreenCandidate screen = Find(screens, configuredScreenId);
            return screen != null && IsSelectable(screen, excludedScreenId) ? screen : null;
        }

        /// <summary>
        /// Size of the screen an Editor preview imitates: the configured one if
        /// attached, else the first non-primary screen, else the primary one.
        /// </summary>
        public static Size PreviewSize(IList<ScreenCandidate> screens, String configuredScreenId)
        {
            ScreenCandidate configured = Find(screens, configuredScreenId);
            if (configured != null)
                return configured.Bounds.Size;
            ScreenCandidate fallback = null;
            foreach (ScreenCandidate screen in screens)
            {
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

        private static ScreenCandidate Find(IList<ScreenCandidate> screens, String screenId)
        {
            if (String.IsNullOrEmpty(screenId))
                return null;
            foreach (ScreenCandidate screen in screens)
            {
                if (SameText(screen.Id, screenId))
                    return screen;
            }
            if (String.IsNullOrEmpty(ScreenCandidate.NameOfId(screenId)))
                return null;
            ScreenCandidate sameName = null;
            foreach (ScreenCandidate screen in screens)
            {
                if (!screen.HasNameAndSizeOf(screenId))
                    continue;
                if (sameName != null)
                    return null; // can't tell which one was meant
                sameName = screen;
            }
            return sameName;
        }

        private static Size Larger(Size size, Size otherSize)
        {
            return new Size(Math.Max(size.Width, otherSize.Width), Math.Max(size.Height, otherSize.Height));
        }

        private static bool SameText(String text, String otherText)
        {
            return !String.IsNullOrEmpty(otherText) && String.Equals(text, otherText, StringComparison.OrdinalIgnoreCase);
        }
    }
}
