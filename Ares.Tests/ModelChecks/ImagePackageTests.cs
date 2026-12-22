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
        private const String MusicDir = @"C:\AresTest\Music";
        private const String SoundDir = @"C:\AresTest\Sounds";
        private const String ImagesDir = @"C:\AresTest\Images";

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
            Assert.AreEqual(Path.Combine(ImagesDir, @"maps\tavern.jpg"), entries[0].Value);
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
        public void CollectImageEntries_ExportedElements()
        {
            IList<IXmlWritable> elements = new List<IXmlWritable>();
            elements.Add(CreateImage("map.png"));

            CollectionAssert.AreEqual(new[] { "Images/map.png" }, EntryNames(Exporter.CollectImageEntries(elements)));
        }

        [TestMethod]
        public void MapEntry_Images_TargetsImagesDir()
        {
            Assert.AreEqual(Path.Combine(ImagesDir, @"maps\tavern.jpg"),
                Path.GetFullPath(Importer.MapEntry("Images/maps/tavern.jpg", MusicDir, SoundDir, ImagesDir)));
        }

        [TestMethod]
        public void MapEntry_ImagesDotDot_Refused()
        {
            Assert.IsNull(Importer.MapEntry("Images/../evil.exe", MusicDir, SoundDir, ImagesDir));
        }

        [TestMethod]
        public void MapEntry_ImagesNonImageFile_Refused()
        {
            Assert.IsNull(Importer.MapEntry("Images/desktop.ini", MusicDir, SoundDir, ImagesDir));
            Assert.IsNull(Importer.MapEntry("Images/run.exe", MusicDir, SoundDir, ImagesDir));
        }

        [TestMethod]
        public void MapEntry_ImagesWithoutImagesDir_Refused()
        {
            Assert.IsNull(Importer.MapEntry("Images/map.png", MusicDir, SoundDir, String.Empty));
        }

        [TestMethod]
        public void MapEntry_ProjectNamedImagesX_IsProject()
        {
            Assert.AreEqual(String.Empty, Importer.MapEntry("ImagesX.ares", MusicDir, SoundDir, ImagesDir));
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
