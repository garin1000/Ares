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
using System.IO;
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Data
{
    /// <summary>
    /// Image paths in projects (elements and the idle image) must stay inside
    /// the images directory: a crafted project must not make a player open
    /// any other file, e.g. on a network share.
    /// </summary>
    [TestClass]
    public class ImagePathsTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly string Dir = Path.Combine(Root, "Images");

        [TestMethod]
        public void Relative_ResolvedInsideTheDirectory()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(Dir, "maps/a.jpg", out full));
            Assert.AreEqual(Path.Combine(Dir, "maps", "a.jpg"), full);
        }

        [TestMethod]
        public void BackslashesFromWindowsProjects_Resolved()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(Dir, @"maps\a.jpg", out full));
            Assert.AreEqual(Path.Combine(Dir, "maps", "a.jpg"), full);
        }

        [TestMethod]
        public void DirectoryWithTrailingSeparator_Resolved()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(Dir + Path.DirectorySeparatorChar, "a.jpg", out full));
            Assert.AreEqual(Path.Combine(Dir, "a.jpg"), full);
        }

        [TestMethod]
        public void InnerDotDotStayingInside_Resolved()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(Dir, @"maps\..\a.jpg", out full));
            Assert.AreEqual(Path.Combine(Dir, "a.jpg"), full);
        }

        [TestMethod]
        public void Empty_Refused()
        {
            AssertRefused("");
            AssertRefused(null);
        }

        [TestMethod]
        public void Rooted_Refused()
        {
            AssertRefused(Path.Combine(Dir, "a.jpg"));
            AssertRefused(@"\a.jpg");
            AssertRefused("/a.jpg");
            if (OperatingSystem.IsWindows())
            {
                AssertRefused(@"\\server\share\a.jpg");
                AssertRefused("D:a.jpg"); // on Linux "D:a.jpg" is a file name
            }
        }

        [TestMethod]
        public void LeavingTheDirectory_Refused()
        {
            AssertRefused(@"..\a.jpg");
            AssertRefused("../a.jpg");
            AssertRefused(@"maps\..\..\Other\a.jpg");
            // a sibling directory whose name starts like the images directory
            AssertRefused(@"..\Images2\a.jpg");
        }

        [TestMethod]
        public void NullCharacter_Refused()
        {
            AssertRefused("a\0b.jpg");
        }

        [TestMethod]
        public void InvalidOnWindows_Refused()
        {
            if (!OperatingSystem.IsWindows())
                return; // valid file name characters on Linux
            AssertRefused("a|b.jpg");
            AssertRefused("a<b.jpg");
        }

        [TestMethod]
        public void AlternateDataStreamOnWindows_Refused()
        {
            if (!OperatingSystem.IsWindows())
                return; // a valid file name on Linux
            AssertRefused("a.jpg:stream");
        }

        [TestMethod]
        public void TheDirectoryItself_Refused()
        {
            AssertRefused(".");
            AssertRefused("./");
            AssertRefused(@"maps\..\");
        }

        [TestMethod]
        public void RootAsImagesDirectory_Resolved()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(Root, "maps/a.jpg", out full));
            Assert.AreEqual(Path.Combine(Root, "maps", "a.jpg"), full);
        }

        [TestMethod]
        public void NoImagesDirectory_Refused()
        {
            string full;
            Assert.IsFalse(ImagePaths.TryResolve("", "a.jpg", out full));
            Assert.IsNull(full);
        }

        private static void AssertRefused(string relativePath)
        {
            string full;
            Assert.IsFalse(ImagePaths.TryResolve(Dir, relativePath, out full), "accepted: " + relativePath);
            Assert.IsNull(full);
        }
    }
}
