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

namespace Ares.Players
{
    /// <summary>A screen as reported to a controller.</summary>
    public class ImageScreenInfo
    {
        public const byte SelectedFlag = 1;
        public const byte PrimaryFlag = 2;
        public const byte SelectableFlag = 4;

        public ImageScreenInfo(String deviceName, int width, int height, bool isSelected, bool isPrimary, bool isSelectable)
        {
            DeviceName = deviceName;
            Width = width;
            Height = height;
            IsSelected = isSelected;
            IsPrimary = isPrimary;
            IsSelectable = isSelectable;
        }

        public String DeviceName { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool IsSelected { get; private set; }
        public bool IsPrimary { get; private set; }
        public bool IsSelectable { get; private set; }
    }

    /// <summary>The image display state as reported to a controller.</summary>
    public class ImageScreens
    {
        public ImageScreens(bool enabled, IList<ImageScreenInfo> screens)
        {
            Enabled = enabled;
            Screens = screens;
        }

        public bool Enabled { get; private set; }
        public IList<ImageScreenInfo> Screens { get; private set; }
    }

    /// <summary>
    /// Encoding of the image screen messages of the controller protocol
    /// (pure; see docs/IMAGE_DISPLAY.md and the golden file in Ares.Tests).
    /// </summary>
    public static class ImageScreenProtocol
    {
        public const byte RequestScreensCommand = 17;
        public const byte SetDisplayCommand = 18;
        public const byte HideImagesCommand = 19;
        public const byte ScreensMessage = 21;
        public const int MaxDeviceNameBytes = 256;

        /// <summary>The whole screen list (message 21) as one array.</summary>
        public static byte[] EncodeScreenList(ImageScreens screens)
        {
            List<byte> message = new List<byte>();
            message.AddRange(new byte[] { ScreensMessage, 0, (byte)(screens.Enabled ? 1 : 0) });
            foreach (ImageScreenInfo screen in screens.Screens)
            {
                message.AddRange(new byte[] { ScreensMessage, 1, Flags(screen) });
                AddInt32(message, screen.Width);
                AddInt32(message, screen.Height);
                AddString(message, screen.DeviceName);
            }
            message.AddRange(new byte[] { ScreensMessage, 2, 0 });
            return message.ToArray();
        }

        /// <summary>
        /// Reads the data of a set-display command (18) after its command byte.
        /// read(n) returns the next n bytes, or null if they don't arrive.
        /// A name that is too long is read completely, then rejected.
        /// </summary>
        /// <returns>false if the data is incomplete or invalid</returns>
        public static bool TryReadSetDisplay(Func<int, byte[]> read, out bool enabled, out String deviceName)
        {
            enabled = false;
            deviceName = String.Empty;
            byte[] enabledBytes = read(4);
            if (enabledBytes == null)
                return false;
            byte[] lengthBytes = read(2);
            if (lengthBytes == null)
                return false;
            int length = lengthBytes[0] * 256 + lengthBytes[1];
            byte[] nameBytes = length > 0 ? read(length) : new byte[0];
            if (nameBytes == null || length > MaxDeviceNameBytes)
                return false;
            enabled = ToInt32(enabledBytes) == 1;
            deviceName = System.Text.Encoding.UTF8.GetString(nameBytes);
            return true;
        }

        private static byte Flags(ImageScreenInfo screen)
        {
            byte flags = 0;
            if (screen.IsSelected)
                flags |= ImageScreenInfo.SelectedFlag;
            if (screen.IsPrimary)
                flags |= ImageScreenInfo.PrimaryFlag;
            if (screen.IsSelectable)
                flags |= ImageScreenInfo.SelectableFlag;
            return flags;
        }

        private static void AddInt32(List<byte> message, int value)
        {
            message.Add((byte)(value >> 24));
            message.Add((byte)(value >> 16));
            message.Add((byte)(value >> 8));
            message.Add((byte)value);
        }

        private static void AddString(List<byte> message, String value)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(value ?? String.Empty);
            message.Add((byte)(bytes.Length >> 8));
            message.Add((byte)bytes.Length);
            message.AddRange(bytes);
        }

        private static int ToInt32(byte[] bytes)
        {
            return (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3];
        }
    }
}
