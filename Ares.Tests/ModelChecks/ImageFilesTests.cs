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
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// Image elements store paths relative to the images directory; files
    /// outside it can't be used.
    /// </summary>
    [TestClass]
    public class ImageFilesTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly string ImagesDir = Path.Combine(Root, "AresTest", "Images");

        [TestMethod]
        public void MusicList_RefusesImages()
        {
            Assert.IsFalse(ImageFiles.ContainerAcceptsImages(Ares.Data.DataModule.ElementFactory.CreateSequentialBackgroundMusicList("L")));
            Assert.IsFalse(ImageFiles.ContainerAcceptsImages(Ares.Data.DataModule.ElementFactory.CreateRandomBackgroundMusicList("L")));
        }

        [TestMethod]
        public void BackgroundSounds_RefusesImages()
        {
            Ares.Data.IBackgroundSounds sounds = Ares.Data.DataModule.ElementFactory.CreateBackgroundSounds("B");
            Assert.IsFalse(ImageFiles.ContainerAcceptsImages(sounds));
            Assert.IsFalse(ImageFiles.ContainerAcceptsImages(sounds.AddElement("C")));
        }

        [TestMethod]
        public void Macro_RefusesImages()
        {
            Assert.IsFalse(ImageFiles.ContainerAcceptsImages(Ares.Data.DataModule.ElementFactory.CreateMacro("M")));
        }

        [TestMethod]
        public void Sequential_AcceptsImages()
        {
            Assert.IsTrue(ImageFiles.ContainerAcceptsImages(Ares.Data.DataModule.ElementFactory.CreateSequentialContainer("S")));
            Assert.IsTrue(ImageFiles.ContainerAcceptsImages(Ares.Data.DataModule.ElementFactory.CreateParallelContainer("P")));
            Assert.IsTrue(ImageFiles.ContainerAcceptsImages(Ares.Data.DataModule.ElementFactory.CreateChoiceContainer("C")));
        }

        [TestMethod]
        public void MayAddToContainer_ImageOnlyWhereAccepted()
        {
            Ares.Data.IImageEffect image = Ares.Data.DataModule.ElementFactory.CreateImageEffect("I");

            Assert.IsFalse(ImageFiles.MayAddToContainer(Ares.Data.DataModule.ElementFactory.CreateSequentialBackgroundMusicList("L"), image));
            Assert.IsTrue(ImageFiles.MayAddToContainer(Ares.Data.DataModule.ElementFactory.CreateSequentialContainer("S"), image));
        }

        [TestMethod]
        public void MayAddToContainer_WrappedOrLinkedImage()
        {
            // rows of a container grid, mode elements and links all carry the image inside
            Ares.Data.IImageEffect image = Ares.Data.DataModule.ElementFactory.CreateImageEffect("I");
            Ares.Data.ISequentialContainer scene = Ares.Data.DataModule.ElementFactory.CreateSequentialContainer("S");
            Ares.Data.IXmlWritable row = scene.AddElement(image);
            Ares.Data.IXmlWritable modeElement = Ares.Data.DataModule.ElementFactory.CreateModeElement("M", image);
            Ares.Data.IXmlWritable link = Ares.Data.DataModule.ElementFactory.CreateReferenceElement(image.Id);
            Ares.Data.IElement musicList = Ares.Data.DataModule.ElementFactory.CreateRandomBackgroundMusicList("L");

            Assert.IsFalse(ImageFiles.MayAddToContainer(musicList, row), "row");
            Assert.IsFalse(ImageFiles.MayAddToContainer(musicList, modeElement), "mode element");
            Assert.IsFalse(ImageFiles.MayAddToContainer(musicList, link), "link");
        }

        [TestMethod]
        public void MayAddToContainer_MusicListOfAModeElement()
        {
            Ares.Data.IImageEffect image = Ares.Data.DataModule.ElementFactory.CreateImageEffect("I");
            Ares.Data.IModeElement modeElement = Ares.Data.DataModule.ElementFactory.CreateModeElement("M",
                Ares.Data.DataModule.ElementFactory.CreateSequentialBackgroundMusicList("L"));

            Assert.IsFalse(ImageFiles.MayAddToContainer(modeElement, image));
        }

        [TestMethod]
        public void MayAddToContainer_OtherElementsUnchanged()
        {
            // the other rules (e.g. no modes in containers) are the callers'
            Ares.Data.IElement file = Ares.Data.DataModule.ElementFactory.CreateFileElement("a.mp3", Ares.Data.SoundFileType.Music);

            Assert.IsTrue(ImageFiles.MayAddToContainer(Ares.Data.DataModule.ElementFactory.CreateSequentialBackgroundMusicList("L"), file));
        }

        [TestMethod]
        public void KnownExtensions()
        {
            Assert.IsTrue(ImageFiles.IsImageFile(Path.Combine(Root, "a", "tavern.jpg")));
            Assert.IsTrue(ImageFiles.IsImageFile("tavern.JPEG"));
            Assert.IsTrue(ImageFiles.IsImageFile("map.png"));
            Assert.IsTrue(ImageFiles.IsImageFile("map.bmp"));
            Assert.IsTrue(ImageFiles.IsImageFile("map.gif"));
            Assert.IsTrue(ImageFiles.IsImageFile("map.webp"));
            Assert.IsFalse(ImageFiles.IsImageFile("song.mp3"));
            Assert.IsFalse(ImageFiles.IsImageFile("jpg"));
        }

        [TestMethod]
        public void FileDialogPattern_ListsAllExtensions()
        {
            Assert.AreEqual("*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp", ImageFiles.FileDialogPattern);
        }

        [TestMethod]
        public void InsideDir()
        {
            string relativePath;

            Assert.IsTrue(ImageFiles.TryGetRelativePath(ImagesDir, Path.Combine(ImagesDir, "Taverns", "inn.jpg"), out relativePath));

            Assert.AreEqual(Path.Combine("Taverns", "inn.jpg"), relativePath);
        }

        [TestMethod]
        public void InsideDir_DirectoryWithTrailingSeparator()
        {
            string relativePath;

            Assert.IsTrue(ImageFiles.TryGetRelativePath(ImagesDir + Path.DirectorySeparatorChar, Path.Combine(ImagesDir, "inn.jpg"), out relativePath));

            Assert.AreEqual("inn.jpg", relativePath);
        }

        [TestMethod]
        public void SiblingPrefixDir_Refused()
        {
            string relativePath;

            Assert.IsFalse(ImageFiles.TryGetRelativePath(ImagesDir, Path.Combine(Root, "AresTest", "Images2", "inn.jpg"), out relativePath));
        }

        [TestMethod]
        public void EmptyImagesDirectory_Refused()
        {
            string relativePath;

            Assert.IsFalse(ImageFiles.TryGetRelativePath(String.Empty, Path.Combine(ImagesDir, "inn.jpg"), out relativePath));
        }

        [TestMethod]
        public void InvalidImagesDirectory_Refused()
        {
            string relativePath;

            Assert.IsFalse(ImageFiles.TryGetRelativePath("bad\0dir", Path.Combine(ImagesDir, "inn.jpg"), out relativePath));
        }

        [TestMethod]
        public void DotDot_Refused()
        {
            string relativePath;

            Assert.IsFalse(ImageFiles.TryGetRelativePath(ImagesDir, Path.Combine(ImagesDir, "..", "Other", "inn.jpg"), out relativePath));
        }

        [TestMethod]
        public void TheDirectoryItself_Refused()
        {
            string relativePath;

            Assert.IsFalse(ImageFiles.TryGetRelativePath(ImagesDir, ImagesDir + Path.DirectorySeparatorChar, out relativePath));
        }
    }
}
