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
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Playing
{
    [TestClass]
    public class ImagePlayerTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly ImageItem Map = new ImageItem(Path.Combine(Root, "Img", "map.png"), ImageFitMode.Fit, 100);

        [TestMethod]
        public void AddOverlay_ImagesNotShown_Refused()
        {
            // the display can be switched off between the caller's check and AddOverlay:
            // an overlay added then would block its element while nobody sees it
            ImagePlayer images = new ImagePlayer();
            images.SetImagesShown(true);
            images.SetImagesShown(false);

            int handle = images.AddOverlay(Map, new Object());

            Assert.AreEqual(0, handle);
            Assert.AreEqual(0, images.GetSnapshot().Overlays.Count);
        }

        [TestMethod]
        public void AddOverlay_ImagesShown_Added()
        {
            ImagePlayer images = new ImagePlayer();
            images.SetImagesShown(true);

            int handle = images.AddOverlay(Map, new Object());

            Assert.AreNotEqual(0, handle);
            Assert.AreEqual(1, images.GetSnapshot().Overlays.Count);
        }
    }
}
