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
    /// An image file dropped onto an image element sets its file and keeps the
    /// other values; a still default title is replaced by the file name, in
    /// the same undo step.
    /// </summary>
    [TestClass]
    public class ImageFileDroppedActionTests
    {
        private const string DefaultTitle = "New Image";
        private static readonly string NewFile = System.IO.Path.Combine("maps", "Old Harbour.png");
        private static readonly string OldFile = System.IO.Path.Combine("old", "tavern.jpg");

        [TestInitialize]
        public void ResetActions()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
        }

        [TestMethod]
        public void Do_SetsTheFileAndKeepsTheOtherValues()
        {
            IImageEffect image = CreateImage("Tavern");

            Drop(image, null);

            Assert.AreEqual(NewFile, image.FilePath);
            Assert.AreEqual(ImageLayer.Overlay, image.Layer);
            Assert.AreEqual(ImageFitMode.Stretch, image.FitMode);
            Assert.AreEqual(30, image.MaximumSizePercent);
            Assert.IsFalse(image.HidesOverlays);
        }

        [TestMethod]
        public void Do_DefaultTitle_RenamedAfterTheFile()
        {
            IImageEffect image = CreateImage(DefaultTitle);
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement(DefaultTitle, image);

            Drop(image, modeElement);

            Assert.AreEqual("Old Harbour", image.Title);
            Assert.AreEqual("Old Harbour", modeElement.Title);
        }

        [TestMethod]
        public void Do_TitleFromThePreviousFile_RenamedAfterTheNewFile()
        {
            IImageEffect image = CreateImage("tavern");
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement("tavern", image);

            Drop(image, modeElement);

            Assert.AreEqual("Old Harbour", image.Title);
            Assert.AreEqual("Old Harbour", modeElement.Title);
        }

        [TestMethod]
        public void Do_OwnTitle_Kept()
        {
            IImageEffect image = CreateImage("Harbour scene");

            Drop(image, null);

            Assert.AreEqual("Harbour scene", image.Title);
        }

        [TestMethod]
        public void Undo_RestoresFileAndTitleInOneStep()
        {
            IImageEffect image = CreateImage(DefaultTitle);
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement(DefaultTitle, image);
            Drop(image, modeElement);

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Assert.AreEqual(OldFile, image.FilePath);
            Assert.AreEqual(DefaultTitle, image.Title);
            Assert.AreEqual(DefaultTitle, modeElement.Title);
            Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo, "more than one undo step");
        }

        [TestMethod]
        public void Redo_SetsFileAndTitleAgain()
        {
            IImageEffect image = CreateImage(DefaultTitle);
            Drop(image, null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Ares.Editor.Actions.Actions.Instance.Redo(null);

            Assert.AreEqual(NewFile, image.FilePath);
            Assert.AreEqual("Old Harbour", image.Title);
        }

        private static void Drop(IImageEffect image, IModeElement modeElement)
        {
            Ares.Editor.Actions.Actions.Instance.AddNew(
                new ImageFileDroppedAction(image, modeElement, NewFile, DefaultTitle), null);
        }

        private static IImageEffect CreateImage(string title)
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect(title);
            image.FilePath = OldFile;
            image.Layer = ImageLayer.Overlay;
            image.FitMode = ImageFitMode.Stretch;
            image.MaximumSizePercent = 30;
            image.HidesOverlays = false;
            return image;
        }
    }
}
