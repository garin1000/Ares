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
using System.IO;
using System.Text;
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Data
{
    [TestClass]
    public class ImageEffectTests
    {
        private string m_TempDir;

        [TestCleanup]
        public void DeleteTempDir()
        {
            if (m_TempDir != null && Directory.Exists(m_TempDir))
            {
                Directory.Delete(m_TempDir, true);
            }
        }

        [TestMethod]
        public void CreateImageEffect_HasDefaults()
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Tavern");

            Assert.AreEqual("Tavern", image.Title);
            Assert.AreEqual(String.Empty, image.FilePath);
            Assert.AreEqual(ImageLayer.Background, image.Layer);
            Assert.AreEqual(ImageFitMode.Fit, image.FitMode);
            Assert.AreEqual(80, image.MaximumSizePercent);
            Assert.IsTrue(image.HidesOverlays);
        }

        [TestMethod]
        public void ExportImport_RoundTripsAllProperties()
        {
            IImageEffect image = CreateOverlay("Letter", Path.Combine("Handouts", "letter.png"));

            IImageEffect read = (IImageEffect)RoundTrip(image)[0];

            Assert.AreEqual("Letter", read.Title);
            Assert.AreEqual(Path.Combine("Handouts", "letter.png"), read.FilePath);
            Assert.AreEqual(ImageLayer.Overlay, read.Layer);
            Assert.AreEqual(ImageFitMode.Stretch, read.FitMode);
            Assert.AreEqual(30, read.MaximumSizePercent);
            Assert.IsFalse(read.HidesOverlays);
        }

        [TestMethod]
        public void Read_MissingAttributes_UsesDefaults()
        {
            IImageEffect read = (IImageEffect)Import("<ImageEffect Id=\"1\" Title=\"Bare\"/>");

            Assert.AreEqual("Bare", read.Title);
            Assert.AreEqual(String.Empty, read.FilePath);
            Assert.AreEqual(ImageLayer.Background, read.Layer);
            Assert.AreEqual(ImageFitMode.Fit, read.FitMode);
            Assert.AreEqual(80, read.MaximumSizePercent);
            Assert.IsTrue(read.HidesOverlays);
        }

        [TestMethod]
        public void Read_UnknownLayerAndFitNames_FallBackToDefaults()
        {
            IImageEffect read = (IImageEffect)Import("<ImageEffect Id=\"1\" Title=\"T\" Layer=\"Hologram\" FitMode=\"Zoom\"/>");

            Assert.AreEqual(ImageLayer.Background, read.Layer);
            Assert.AreEqual(ImageFitMode.Fit, read.FitMode);
        }

        [TestMethod]
        public void Read_LayerAndFitAsNumbers_FallBackToDefaults()
        {
            IImageEffect read = (IImageEffect)Import("<ImageEffect Id=\"1\" Title=\"T\" Layer=\"1\" FitMode=\"2\"/>");

            Assert.AreEqual(ImageLayer.Background, read.Layer);
            Assert.AreEqual(ImageFitMode.Fit, read.FitMode);
        }

        [TestMethod]
        public void Read_MaxSizeOutOfRange_IsClamped()
        {
            IImageEffect tooBig = (IImageEffect)Import("<ImageEffect Id=\"1\" Title=\"T\" MaximumSizePercent=\"250\"/>");
            IImageEffect tooSmall = (IImageEffect)Import("<ImageEffect Id=\"2\" Title=\"T\" MaximumSizePercent=\"-5\"/>");

            Assert.AreEqual(100, tooBig.MaximumSizePercent);
            Assert.AreEqual(1, tooSmall.MaximumSizePercent);
        }

        [TestMethod]
        public void ImageInSequentialContainer_RoundTrips_FollowingSiblingKept()
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            container.AddElement(CreateOverlay("Letter", "letter.png"));
            container.AddElement(DataModule.ElementFactory.CreateFileElement("door.wav", SoundFileType.SoundEffect));

            ISequentialContainer read = (ISequentialContainer)RoundTrip(container)[0];

            IList<ISequentialElement> elements = read.GetElements();
            Assert.AreEqual(2, elements.Count);
            Assert.AreEqual("letter.png", ((IImageEffect)elements[0].InnerElement).FilePath);
            Assert.IsInstanceOfType(elements[1].InnerElement, typeof(IFileElement));
        }

        [TestMethod]
        public void Read_NonEmptyElement_FollowingSiblingKept()
        {
            IList<IXmlWritable> elements = DataModule.ProjectManager.ImportElementsFromString(
                "<?xml version=\"1.0\" encoding=\"utf-16\"?><ExportedElements>"
                + "<ImageEffect Id=\"1\" Title=\"T\" FilePath=\"a.png\"><Future Value=\"x\"/></ImageEffect>"
                + "<ImageEffect Id=\"2\" Title=\"U\" FilePath=\"b.png\"/>"
                + "</ExportedElements>");

            Assert.AreEqual(2, elements.Count);
            Assert.AreEqual("a.png", ((IImageEffect)elements[0]).FilePath);
            Assert.AreEqual("b.png", ((IImageEffect)elements[1]).FilePath);
        }

        [TestMethod]
        public void ImageModeElement_SaveLoadProject_RoundTrips()
        {
            m_TempDir = Path.Combine(Path.GetTempPath(), "AresImageEffectTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_TempDir);
            string fileName = Path.Combine(m_TempDir, "images.ares");
            IProject project = DataModule.ProjectManager.CreateProject("P");
            IMode mode = project.AddMode("M");
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement("Tavern", CreateOverlay("Tavern", "tavern.jpg"));
            modeElement.Trigger = DataModule.ElementFactory.CreateNoTrigger();
            mode.AddElement(modeElement);

            DataModule.ProjectManager.SaveProject(project, fileName);
            IProject loaded = DataModule.ProjectManager.LoadProject(fileName);

            IList<IModeElement> loadedElements = loaded.GetModes()[0].GetElements();
            Assert.AreEqual(1, loadedElements.Count);
            IImageEffect loadedImage = (IImageEffect)loadedElements[0].StartElement;
            Assert.AreEqual("tavern.jpg", loadedImage.FilePath);
            Assert.AreEqual(ImageLayer.Overlay, loadedImage.Layer);
        }

        [TestMethod]
        public void Clone_CopiesImageProperties()
        {
            IImageEffect image = CreateOverlay("Letter", "letter.png");

            IImageEffect clone = (IImageEffect)image.Clone();

            Assert.AreNotEqual(image.Id, clone.Id);
            Assert.AreEqual("letter.png", clone.FilePath);
            Assert.AreEqual(ImageLayer.Overlay, clone.Layer);
            Assert.AreEqual(ImageFitMode.Stretch, clone.FitMode);
            Assert.AreEqual(30, clone.MaximumSizePercent);
            Assert.IsFalse(clone.HidesOverlays);
        }

        [TestMethod]
        public void Visit_CallsVisitImageEffect()
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("T");
            RecordingVisitor visitor = new RecordingVisitor();

            image.Visit(visitor);

            Assert.AreSame(image, visitor.VisitedImage);
        }

        [TestMethod]
        public void ContainerGetFileElements_IgnoresImages()
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            container.AddElement(CreateOverlay("Letter", "letter.png"));
            IFileElement sound = DataModule.ElementFactory.CreateFileElement("door.wav", SoundFileType.SoundEffect);
            container.AddElement(sound);

            CollectionAssert.AreEqual(new IFileElement[] { sound }, new List<IFileElement>(container.GetFileElements()));
        }

        private static IImageEffect CreateOverlay(string title, string filePath)
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect(title);
            image.FilePath = filePath;
            image.Layer = ImageLayer.Overlay;
            image.FitMode = ImageFitMode.Stretch;
            image.MaximumSizePercent = 30;
            image.HidesOverlays = false;
            return image;
        }

        private static IList<IXmlWritable> RoundTrip(IXmlWritable element)
        {
            StringBuilder xml = new StringBuilder();
            DataModule.ProjectManager.ExportElements(new List<IXmlWritable> { element }, xml);
            return DataModule.ProjectManager.ImportElementsFromString(xml.ToString());
        }

        private static IXmlWritable Import(string elementXml)
        {
            IList<IXmlWritable> elements = DataModule.ProjectManager.ImportElementsFromString(
                "<?xml version=\"1.0\" encoding=\"utf-16\"?><ExportedElements>" + elementXml + "</ExportedElements>");
            Assert.AreEqual(1, elements.Count);
            return elements[0];
        }

        private class RecordingVisitor : IElementVisitor
        {
            public IImageEffect VisitedImage { get; private set; }

            public void VisitImageEffect(IImageEffect imageEffect) { VisitedImage = imageEffect; }
            public void VisitFileElement(IFileElement fileElement) { }
            public void VisitWebRadioElement(IWebRadioElement webRadioElement) { }
            public void VisitSequentialContainer(ISequentialContainer sequentialContainer) { }
            public void VisitParallelContainer(IElementContainer<IParallelElement> parallelContainer) { }
            public void VisitChoiceContainer(IElementContainer<IChoiceElement> choiceContainer) { }
            public void VisitSequentialMusicList(ISequentialBackgroundMusicList musicList) { }
            public void VisitRandomMusicList(IRandomBackgroundMusicList musicList) { }
            public void VisitMacro(IMacro macro) { }
            public void VisitMacroCommand(IMacroCommand macroCommand) { }
            public void VisitReference(IReferenceElement reference) { }
            public void VisitMusicByTags(IMusicByTags musicByTags) { }
        }
    }
}
