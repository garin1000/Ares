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
        private const string Dir = @"C:\Images";

        [TestMethod]
        public void Relative_ResolvedInsideTheDirectory()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(Dir, @"maps\a.jpg", out full));
            Assert.AreEqual(@"C:\Images\maps\a.jpg", full);
        }

        [TestMethod]
        public void DirectoryWithTrailingSeparator_Resolved()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(@"C:\Images\", "a.jpg", out full));
            Assert.AreEqual(@"C:\Images\a.jpg", full);
        }

        [TestMethod]
        public void InnerDotDotStayingInside_Resolved()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(Dir, @"maps\..\a.jpg", out full));
            Assert.AreEqual(@"C:\Images\a.jpg", full);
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
            AssertRefused(@"C:\Images\a.jpg");
            AssertRefused(@"\\server\share\a.jpg");
            AssertRefused(@"\a.jpg");
            AssertRefused(@"D:a.jpg");
        }

        [TestMethod]
        public void LeavingTheDirectory_Refused()
        {
            AssertRefused(@"..\a.jpg");
            AssertRefused(@"maps\..\..\Other\a.jpg");
            // a sibling directory whose name starts like the images directory
            AssertRefused(@"..\Images2\a.jpg");
        }

        [TestMethod]
        public void Invalid_Refused()
        {
            AssertRefused("a|b.jpg");
        }

        [TestMethod]
        public void Colon_Refused()
        {
            AssertRefused("a.jpg:stream");
        }

        [TestMethod]
        public void TheDirectoryItself_Refused()
        {
            AssertRefused(".");
        }

        [TestMethod]
        public void DriveRootAsImagesDirectory_Resolved()
        {
            string full;
            Assert.IsTrue(ImagePaths.TryResolve(@"C:\", @"maps\a.jpg", out full));
            Assert.AreEqual(@"C:\maps\a.jpg", full);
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
