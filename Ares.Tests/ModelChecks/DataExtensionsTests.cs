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
using Ares.Data;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// An overlay stays shown until its element is stopped, so a mode element
    /// containing one is endless (trigger editor label, macro "wait for end").
    /// </summary>
    [TestClass]
    public class DataExtensionsTests
    {
        [TestMethod]
        public void IsEndless_Overlay_True()
        {
            Assert.IsTrue(ModeElementWith(CreateImage(ImageLayer.Overlay)).IsEndless());
        }

        [TestMethod]
        public void IsEndless_Background_False() // (G)
        {
            Assert.IsFalse(ModeElementWith(CreateImage(ImageLayer.Background)).IsEndless());
        }

        [TestMethod]
        public void IsEndless_ParallelWithOverlay_True()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(CreateImage(ImageLayer.Background));
            scene.AddElement(CreateImage(ImageLayer.Overlay));

            Assert.IsTrue(ModeElementWith(scene).IsEndless());
        }

        [TestMethod]
        public void IsEndless_LinkToOverlay_True()
        {
            IImageEffect overlay = CreateImage(ImageLayer.Overlay);
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(DataModule.ElementFactory.CreateReferenceElement(overlay.Id));

            Assert.IsTrue(ModeElementWith(scene).IsEndless());
        }

        private static IImageEffect CreateImage(ImageLayer layer)
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Image");
            image.FilePath = "map.png";
            image.Layer = layer;
            return image;
        }

        private static IModeElement ModeElementWith(IElement element)
        {
            return DataModule.ElementFactory.CreateModeElement("Mode element", element);
        }
    }
}
