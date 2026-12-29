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
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// Changing an image element sets all its properties at once and restores
    /// all of them on Undo.
    /// </summary>
    [TestClass]
    public class ImageEffectChangeActionTests
    {
        [TestInitialize]
        public void ResetActions()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
        }

        [TestMethod]
        public void Do_SetsAll()
        {
            IImageEffect image = CreateOldImage();

            Ares.Editor.Actions.Actions.Instance.AddNew(CreateChange(image), null);

            AssertNewValues(image);
        }

        [TestMethod]
        public void Undo_RestoresAll()
        {
            IImageEffect image = CreateOldImage();
            Ares.Editor.Actions.Actions.Instance.AddNew(CreateChange(image), null);

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            AssertOldValues(image);
        }

        [TestMethod]
        public void Redo_SetsAllAgain()
        {
            IImageEffect image = CreateOldImage();
            Ares.Editor.Actions.Actions.Instance.AddNew(CreateChange(image), null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Ares.Editor.Actions.Actions.Instance.Redo(null);

            AssertNewValues(image);
        }

        private static IImageEffect CreateOldImage()
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Tavern");
            image.FilePath = @"old\tavern.jpg";
            image.Layer = ImageLayer.Background;
            image.FitMode = ImageFitMode.Fit;
            image.MaximumSizePercent = 50;
            image.HidesOverlays = true;
            return image;
        }

        private static ImageEffectChangeAction CreateChange(IImageEffect image)
        {
            return new ImageEffectChangeAction(image, @"new\map.png", ImageLayer.Overlay, ImageFitMode.Stretch, 30, false);
        }

        private static void AssertNewValues(IImageEffect image)
        {
            Assert.AreEqual(@"new\map.png", image.FilePath);
            Assert.AreEqual(ImageLayer.Overlay, image.Layer);
            Assert.AreEqual(ImageFitMode.Stretch, image.FitMode);
            Assert.AreEqual(30, image.MaximumSizePercent);
            Assert.IsFalse(image.HidesOverlays);
        }

        private static void AssertOldValues(IImageEffect image)
        {
            Assert.AreEqual(@"old\tavern.jpg", image.FilePath);
            Assert.AreEqual(ImageLayer.Background, image.Layer);
            Assert.AreEqual(ImageFitMode.Fit, image.FitMode);
            Assert.AreEqual(50, image.MaximumSizePercent);
            Assert.IsTrue(image.HidesOverlays);
        }
    }
}
