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
using System.Globalization;
using System.IO;
using System.Text;
using Ares.Players;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Players
{
    /// <summary>
    /// Image screen messages of the controller protocol (21 screen list, 18 set
    /// display), checked against the golden vectors shared with the Java side.
    /// </summary>
    [TestClass]
    public class ImageScreenProtocolTests
    {
        private const string Display1 = @"\\.\DISPLAY1";
        private const string Display2 = @"\\.\DISPLAY2";
        private const string Display3 = @"\\.\DISPLAY3";

        [TestMethod]
        public void EncodeScreenList_MatchesGolden()
        {
            ImageScreens screens = new ImageScreens(true, new List<ImageScreenInfo>
            {
                new ImageScreenInfo(Display1, 1920, 1080, false, true, false),
                new ImageScreenInfo(Display2, 2560, 1440, true, false, true),
                new ImageScreenInfo(Display3, 1280, 1024, false, false, true),
            });

            CollectionAssert.AreEqual(Golden("screenList_threeScreens"), ImageScreenProtocol.EncodeScreenList(screens));
        }

        [TestMethod]
        public void EncodeScreen_FlagValues_1_2_4()
        {
            ImageScreens screens = new ImageScreens(true, new List<ImageScreenInfo>
            {
                new ImageScreenInfo("a", 1, 1, true, false, false),
                new ImageScreenInfo("b", 1, 1, false, true, false),
                new ImageScreenInfo("c", 1, 1, false, false, true),
            });

            byte[] bytes = ImageScreenProtocol.EncodeScreenList(screens);

            // start (3) + per screen: 21 1 flags, width, height, length, 1 name byte (14)
            Assert.AreEqual(3 + 3 * 14 + 3, bytes.Length);
            Assert.AreEqual(1, bytes[3 + 2]);
            Assert.AreEqual(2, bytes[3 + 14 + 2]);
            Assert.AreEqual(4, bytes[3 + 2 * 14 + 2]);
        }

        [TestMethod]
        public void EncodeScreenList_NoScreens_StartEndOnly()
        {
            ImageScreens screens = new ImageScreens(false, new List<ImageScreenInfo>());

            CollectionAssert.AreEqual(Golden("screenList_empty"), ImageScreenProtocol.EncodeScreenList(screens));
        }

        /// <summary>(G) The list is written in one piece, start to end.</summary>
        [TestMethod]
        public void EncodeScreenList_IsOneArray()
        {
            ImageScreens screens = new ImageScreens(true, new List<ImageScreenInfo>
            {
                new ImageScreenInfo(Display1, 1920, 1080, false, true, false),
                new ImageScreenInfo(Display2, 2560, 1440, true, false, true),
            });

            byte[] bytes = ImageScreenProtocol.EncodeScreenList(screens);

            CollectionAssert.AreEqual(new byte[] { 21, 0, 1 }, Slice(bytes, 0, 3));
            CollectionAssert.AreEqual(new byte[] { 21, 2, 0 }, Slice(bytes, bytes.Length - 3, 3));
        }

        [TestMethod]
        public void NonAsciiDeviceName_Utf8ByteLength()
        {
            string name = "\u00C9cran \u00FC"; // 7 chars, 9 UTF-8 bytes
            ImageScreens screens = new ImageScreens(true, new List<ImageScreenInfo>
            {
                new ImageScreenInfo(name, 800, 600, false, false, true),
            });

            byte[] bytes = ImageScreenProtocol.EncodeScreenList(screens);

            int lengthOffset = 3 + 3 + 8;
            int length = bytes[lengthOffset] * 256 + bytes[lengthOffset + 1];
            Assert.AreEqual(9, length);
            Assert.AreEqual(name, Encoding.UTF8.GetString(bytes, lengthOffset + 2, length));
            Assert.AreEqual(lengthOffset + 2 + length + 3, bytes.Length);
        }

        [TestMethod]
        public void ParseSetDisplay_Golden()
        {
            bool enabled;
            string deviceName;

            Assert.IsTrue(ReadSetDisplay(Golden("setDisplay_enabled"), out enabled, out deviceName));
            Assert.IsTrue(enabled);
            Assert.AreEqual(Display2, deviceName);

            Assert.IsTrue(ReadSetDisplay(Golden("setDisplay_disabled"), out enabled, out deviceName));
            Assert.IsFalse(enabled);
            Assert.AreEqual(String.Empty, deviceName);
        }

        /// <summary>(G) Only 1 switches the display on.</summary>
        [TestMethod]
        public void ParseSetDisplay_EnabledOtherThanOne_Disabled()
        {
            bool enabled;
            string deviceName;

            Assert.IsTrue(ReadSetDisplay(SetDisplayMessage(2, Display2), out enabled, out deviceName));
            Assert.IsFalse(enabled);
        }

        [TestMethod]
        public void ParseSetDisplay_NameTooLong_Rejected()
        {
            byte[] message = SetDisplayMessage(1, new string('A', ImageScreenProtocol.MaxDeviceNameBytes + 1));
            MemoryStream stream = new MemoryStream(message, 1, message.Length - 1);
            bool enabled;
            string deviceName;

            bool success = ImageScreenProtocol.TryReadSetDisplay(n => ReadExactly(stream, n), out enabled, out deviceName);

            Assert.IsFalse(success);
            // the whole command is consumed, so the next command is read correctly
            Assert.AreEqual(stream.Length, stream.Position);
        }

        [TestMethod]
        public void ParseSetDisplay_MaximumNameLength_Accepted()
        {
            string name = new string('A', ImageScreenProtocol.MaxDeviceNameBytes);
            bool enabled;
            string deviceName;

            Assert.IsTrue(ReadSetDisplay(SetDisplayMessage(1, name), out enabled, out deviceName));
            Assert.AreEqual(name, deviceName);
        }

        [TestMethod]
        public void ParseSetDisplay_Truncated_Fails()
        {
            byte[] golden = Golden("setDisplay_enabled");
            bool enabled;
            string deviceName;

            Assert.IsFalse(ReadSetDisplay(Slice(golden, 0, golden.Length - 3), out enabled, out deviceName));
            Assert.IsFalse(ReadSetDisplay(Slice(golden, 0, 3), out enabled, out deviceName));
        }

        /// <summary>(G) Hide images carries no data, so an old player can skip it.</summary>
        [TestMethod]
        public void HideCommand_IsSingleByte19()
        {
            CollectionAssert.AreEqual(Golden("hideImages"), new[] { ImageScreenProtocol.HideImagesCommand });
        }

        private static bool ReadSetDisplay(byte[] message, out bool enabled, out string deviceName)
        {
            Assert.AreEqual(ImageScreenProtocol.SetDisplayCommand, message[0]);
            MemoryStream stream = new MemoryStream(message, 1, message.Length - 1);
            return ImageScreenProtocol.TryReadSetDisplay(n => ReadExactly(stream, n), out enabled, out deviceName);
        }

        private static byte[] ReadExactly(Stream stream, int count)
        {
            byte[] buffer = new byte[count];
            int read = 0;
            while (read < count)
            {
                int n = stream.Read(buffer, read, count - read);
                if (n == 0)
                    return null;
                read += n;
            }
            return buffer;
        }

        private static byte[] SetDisplayMessage(int enabled, string deviceName)
        {
            byte[] name = Encoding.UTF8.GetBytes(deviceName);
            List<byte> message = new List<byte> { 18, 0, 0, 0, (byte)enabled, (byte)(name.Length >> 8), (byte)(name.Length & 0xFF) };
            message.AddRange(name);
            return message.ToArray();
        }

        private static byte[] Slice(byte[] bytes, int offset, int count)
        {
            byte[] result = new byte[count];
            Array.Copy(bytes, offset, result, 0, count);
            return result;
        }

        private static byte[] Golden(string name)
        {
            string directory = Path.GetDirectoryName(typeof(ImageScreenProtocolTests).Assembly.Location);
            string path = Path.Combine(directory, "Players", "ImageScreenProtocol.golden.txt");
            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;
                int separator = line.IndexOf('=');
                if (line.Substring(0, separator).Trim() != name)
                    continue;
                List<byte> bytes = new List<byte>();
                foreach (string hex in line.Substring(separator + 1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    bytes.Add(byte.Parse(hex, NumberStyles.HexNumber));
                return bytes.ToArray();
            }
            throw new AssertFailedException("No golden vector " + name);
        }
    }
}
