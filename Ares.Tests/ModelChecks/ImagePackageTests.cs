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
using Ares.Data;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AresSettings = Ares.Settings.Settings;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// Images in packages (.apkg): exported under "Images/", imported into the
    /// images directory. The images directory setting is restored afterwards.
    /// </summary>
    [TestClass]
    public class ImagePackageTests
    {
        private static readonly String Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly String MusicDir = Path.Combine(Root, "AresTest", "Music");
        private static readonly String SoundDir = Path.Combine(Root, "AresTest", "Sounds");
        private static readonly String ImagesDir = Path.Combine(Root, "AresTest", "Images");

        private String m_OldImagesDir;

        [TestInitialize]
        public void SetImagesDirectory()
        {
            m_OldImagesDir = AresSettings.Instance.ImagesDirectory;
            AresSettings.Instance.ImagesDirectory = ImagesDir;
        }

        [TestCleanup]
        public void RestoreImagesDirectory()
        {
            AresSettings.Instance.ImagesDirectory = m_OldImagesDir;
        }

        [TestMethod]
        public void CollectImageEntries_ImagesPrefix()
        {
            IProject project = CreateProject(CreateImage(@"maps\tavern.jpg"));

            IList<KeyValuePair<String, String>> entries = Exporter.CollectImageEntries(project);

            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual("Images/maps/tavern.jpg", entries[0].Key);
            Assert.AreEqual(Path.Combine(ImagesDir, "maps", "tavern.jpg"), entries[0].Value);
        }

        [TestMethod]
        public void CollectImageEntries_IncludesIdle()
        {
            IProject project = CreateProject(CreateImage("map.png"));
            project.IdleImageFilePath = "idle.png";

            CollectionAssert.AreEquivalent(new[] { "Images/idle.png", "Images/map.png" }, EntryNames(Exporter.CollectImageEntries(project)));
        }

        [TestMethod]
        public void CollectImageEntries_DuplicatesOnce()
        {
            IProject project = CreateProject(CreateImage("map.png"), CreateImage("map.png"));
            project.IdleImageFilePath = "map.png";

            CollectionAssert.AreEqual(new[] { "Images/map.png" }, EntryNames(Exporter.CollectImageEntries(project)));
        }

        [TestMethod]
        public void CollectImageEntries_OutsideImagesDirectory_LeftOut()
        {
            IProject project = CreateProject(CreateImage("map.png"), CreateImage(Path.Combine("..", "outside.png")));

            CollectionAssert.AreEqual(new[] { "Images/map.png" }, EntryNames(Exporter.CollectImageEntries(project)));
        }

        [TestMethod]
        public void CollectImageEntries_NonImageFile_LeftOut()
        {
            // the import refuses such an entry, and with it the whole package
            IProject project = CreateProject(CreateImage("map.png"), CreateImage(Path.Combine("maps", "old.tif")));

            CollectionAssert.AreEqual(new[] { "Images/map.png" }, EntryNames(Exporter.CollectImageEntries(project)));
        }

        [TestMethod]
        public void ImagePaths_ThenAllFiles_SameInstance_SoundFilesListed()
        {
            IFileElement sound = DataModule.ElementFactory.CreateFileElement("door.wav", SoundFileType.SoundEffect);
            IProject project = CreateProject(CreateImage("map.png"), sound);
            FileLists fileLists = new FileLists();

            fileLists.GetAllImagePaths(project);
            IList<IFileElement> files = fileLists.GetAllFiles(project);

            Assert.AreEqual(1, files.Count);
            Assert.AreSame(sound, files[0]);
        }

        [TestMethod]
        public void CollectImageEntries_ExportedElements()
        {
            IList<IXmlWritable> elements = new List<IXmlWritable>();
            elements.Add(CreateImage("map.png"));

            CollectionAssert.AreEqual(new[] { "Images/map.png" }, EntryNames(Exporter.CollectImageEntries(elements)));
        }

        [TestMethod]
        public void CollectImageEntries_ExportedMode()
        {
            IProject project = CreateProject(CreateImage("map.png"));
            IList<IXmlWritable> modes = new List<IXmlWritable>();
            modes.Add(project.GetModes()[0]);

            CollectionAssert.AreEqual(new[] { "Images/map.png" }, EntryNames(Exporter.CollectImageEntries(modes)));
        }

        [TestMethod]
        public void ImageEntry_GoesIntoTheImagesDirectory()
        {
            Assert.AreEqual(Path.Combine(ImagesDir, "maps", "tavern.jpg"), Target("Images/maps/tavern.jpg"));
        }

        [TestMethod]
        public void ImageEntryLeavingTheImagesDirectory_IsRefused()
        {
            Assert.ThrowsExactly<ArgumentException>(() => Target("Images/../evil.png"));
            Assert.ThrowsExactly<ArgumentException>(() => Target(@"Images\..\..\evil.png"));
        }

        [TestMethod]
        public void NonImageEntryInImages_IsRefused()
        {
            // the images directory defaults to a folder in the user's pictures: nothing else goes there
            Assert.ThrowsExactly<ArgumentException>(() => Target("Images/desktop.ini"));
            Assert.ThrowsExactly<ArgumentException>(() => Target("Images/run.exe"));
        }

        [TestMethod]
        [OSCondition(OperatingSystems.Windows)]
        public void ImageEntryWithColon_IsRefusedOnWindows()
        {
            // "evil.exe:x.png" would write an alternate data stream of a file evil.exe
            Assert.ThrowsExactly<ArgumentException>(() => Target("Images/evil.exe:x.png"));
        }

        [TestMethod]
        public void ImageEntryWithoutImagesDirectory_IsRefused()
        {
            bool isTagsFile;
            Assert.ThrowsExactly<ArgumentException>(() => Importer.GetTargetFileName("Images/map.png", MusicDir, SoundDir, String.Empty, out isTagsFile));
        }

        [TestMethod]
        public void ProjectNamedLikeImages_IsTheProjectEntry()
        {
            Assert.AreEqual(String.Empty, Target("Images of Aventuria.ares"));
        }

        [TestMethod]
        public void MusicAndSounds_StillMapped()
        {
            Assert.AreEqual(Path.Combine(MusicDir, "a.mp3"), Target("Music/a.mp3"));
            Assert.AreEqual(Path.Combine(SoundDir, "b.wav"), Target("Sounds/b.wav"));
        }

        private static String Target(String entryName)
        {
            bool isTagsFile;
            return Importer.GetTargetFileName(entryName, MusicDir, SoundDir, ImagesDir, out isTagsFile);
        }

        private static String[] EntryNames(IList<KeyValuePair<String, String>> entries)
        {
            List<String> names = new List<String>();
            foreach (KeyValuePair<String, String> entry in entries)
            {
                names.Add(entry.Key);
            }
            return names.ToArray();
        }

        private static IImageEffect CreateImage(String filePath)
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Image");
            image.FilePath = filePath;
            return image;
        }

        private static IProject CreateProject(params IElement[] startElements)
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            IMode mode = project.AddMode("Mode");
            foreach (IElement element in startElements)
            {
                mode.AddElement(DataModule.ElementFactory.CreateModeElement(element.Title, element));
            }
            return project;
        }
    }
}
