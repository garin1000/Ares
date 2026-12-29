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
    /// Image files of a project: the list of all of them (for packages and the
    /// "used files" view) and the checks for missing ones. Works in a fresh temp
    /// images directory; the images directory setting is restored afterwards.
    /// </summary>
    [TestClass]
    public class ImageFileChecksTests
    {
        private String m_ImagesDir;
        private String m_OldImagesDir;

        [TestInitialize]
        public void CreateImagesDirectory()
        {
            m_ImagesDir = Path.Combine(Path.GetTempPath(), "AresImageFileChecksTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_ImagesDir);
            File.WriteAllText(Path.Combine(m_ImagesDir, "tavern.jpg"), "not really an image");
            m_OldImagesDir = AresSettings.Instance.ImagesDirectory;
            AresSettings.Instance.ImagesDirectory = m_ImagesDir;
        }

        [TestCleanup]
        public void DeleteImagesDirectory()
        {
            AresSettings.Instance.ImagesDirectory = m_OldImagesDir;
            Directory.Delete(m_ImagesDir, true);
            if (Directory.Exists(m_ImagesDir + "_outside"))
                Directory.Delete(m_ImagesDir + "_outside", true);
        }

        [TestMethod]
        public void GetAllImagePaths_EachOnce()
        {
            IProject project = CreateProject(CreateImage("tavern.jpg"), CreateImage("tavern.jpg"), CreateImage("map.png"));

            IList<String> paths = new FileLists().GetAllImagePaths(project);

            CollectionAssert.AreEquivalent(new[] { InImagesDir("tavern.jpg"), InImagesDir("map.png") }, ToArray(paths));
        }

        [TestMethod]
        public void GetAllImagePaths_CaseOnlyDifference_OnceWhereNamesIgnoreCase()
        {
            IProject project = CreateProject(CreateImage("tavern.jpg"), CreateImage("TAVERN.jpg"));

            IList<String> paths = new FileLists().GetAllImagePaths(project);

            // Linux file names are case-sensitive: two different files
            Assert.AreEqual(OperatingSystem.IsWindows() ? 1 : 2, paths.Count);
        }

        [TestMethod]
        public void GetAllImagePaths_OutsideImagesDirectory_LeftOut()
        {
            IProject project = CreateProject(CreateImage("map.png"), CreateImage(Path.Combine("..", "outside.png")));

            IList<String> paths = new FileLists().GetAllImagePaths(project);

            CollectionAssert.AreEqual(new[] { InImagesDir("map.png") }, ToArray(paths));
        }

        [TestMethod]
        public void GetAllImagePaths_IncludesIdle()
        {
            IProject project = CreateProject(CreateImage("map.png"));
            project.IdleImageFilePath = @"start\idle.png";

            IList<String> paths = new FileLists().GetAllImagePaths(project);

            CollectionAssert.AreEquivalent(new[] { InImagesDir(Path.Combine("start", "idle.png")), InImagesDir("map.png") }, ToArray(paths));
        }

        [TestMethod]
        public void GetAllImagePaths_ThroughContainersAndLinks()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(CreateImage("map.png"));
            IImageEffect linked = CreateImage("letter.png");
            IProject project = CreateProject(scene, DataModule.ElementFactory.CreateReferenceElement(linked.Id));

            IList<String> paths = new FileLists().GetAllImagePaths(project);

            CollectionAssert.AreEquivalent(new[] { InImagesDir("map.png"), InImagesDir("letter.png") }, ToArray(paths));
        }

        [TestMethod]
        public void GetAllImagePaths_SeparatorsNormalized()
        {
            IProject project = CreateProject(CreateImage(@"maps\tavern.jpg"), CreateImage("maps/tavern.jpg"));

            IList<String> paths = new FileLists().GetAllImagePaths(project);

            CollectionAssert.AreEqual(new[] { InImagesDir(Path.Combine("maps", "tavern.jpg")) }, ToArray(paths));
        }

        [TestMethod]
        public void GetAllImagePaths_InvalidSoundPath_Ignored()
        {
            IProject project = CreateProject(CreateImage("map.png"),
                DataModule.ElementFactory.CreateFileElement("bad\0name.wav", SoundFileType.SoundEffect));

            IList<String> paths = new FileLists().GetAllImagePaths(project);

            CollectionAssert.AreEqual(new[] { InImagesDir("map.png") }, ToArray(paths));
        }

        [TestMethod]
        public void GetAllFiles_NoImages()
        {
            IProject project = CreateProject(CreateImage("map.png"));
            project.IdleImageFilePath = "idle.png";

            Assert.AreEqual(0, new FileLists().GetAllFiles(project).Count);
        }

        [TestMethod]
        public void MissingImage_Error()
        {
            IImageEffect image = CreateImage("missing.png");
            IProject project = CreateProject(image);

            IList<ModelError> errors = Check(project, image);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(ModelError.ErrorSeverity.Error, errors[0].Severity);
            StringAssert.Contains(errors[0].Message, InImagesDir("missing.png"));
        }

        [TestMethod]
        public void ExistingImage_NoError()
        {
            IImageEffect image = CreateImage("tavern.jpg");
            IProject project = CreateProject(image);

            Assert.AreEqual(0, Check(project, image).Count);
        }

        [TestMethod]
        public void ImageWithoutFile_Error()
        {
            IImageEffect image = CreateImage(String.Empty);
            IProject project = CreateProject(image);

            IList<ModelError> errors = Check(project, image);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(ModelError.ErrorSeverity.Error, errors[0].Severity);
        }

        [TestMethod]
        public void MissingIdle_ErrorOnProject()
        {
            IProject project = CreateProject(CreateImage("tavern.jpg"));
            project.IdleImageFilePath = "idle.png";

            IList<ModelError> errors = Check(project, project);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(errors[0].Message, InImagesDir("idle.png"));
        }

        [TestMethod]
        public void ExistingImageOutsideImagesDirectory_Error()
        {
            IImageEffect image = CreateImage(Path.Combine("..", CreateOutsideImage()));
            IProject project = CreateProject(image);

            IList<ModelError> errors = Check(project, image);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(ModelError.ErrorSeverity.Error, errors[0].Severity);
        }

        [TestMethod]
        public void ExistingImageWithRootedPath_Error()
        {
            IImageEffect image = CreateImage(Path.Combine(Path.GetDirectoryName(m_ImagesDir), CreateOutsideImage()));
            IProject project = CreateProject(image);

            Assert.AreEqual(1, Check(project, image).Count);
        }

        [TestMethod]
        public void ExistingIdleOutsideImagesDirectory_ErrorOnProject()
        {
            IProject project = CreateProject(CreateImage("tavern.jpg"));
            project.IdleImageFilePath = Path.Combine("..", CreateOutsideImage());

            Assert.AreEqual(1, Check(project, project).Count);
        }

        [TestMethod]
        public void ExistingFileOfAnotherType_Error()
        {
            // the player can't show it, and the package export leaves it out
            File.WriteAllText(InImagesDir("notes.txt"), "text");
            IImageEffect image = CreateImage("notes.txt");
            IProject project = CreateProject(image);

            IList<ModelError> errors = Check(project, image);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(ModelError.ErrorSeverity.Error, errors[0].Severity);
            StringAssert.Contains(errors[0].Message, "notes.txt");
        }

        [TestMethod]
        public void ExistingIdleOfAnotherType_ErrorOnProject()
        {
            File.WriteAllText(InImagesDir("idle.tif"), "not supported");
            IProject project = CreateProject(CreateImage("tavern.jpg"));
            project.IdleImageFilePath = "idle.tif";

            IList<ModelError> errors = Check(project, project);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(errors[0].Message, "idle.tif");
        }

        [TestMethod]
        public void NoIdle_NoError()
        {
            IProject project = CreateProject(CreateImage("tavern.jpg"));

            Assert.AreEqual(0, Check(project, project).Count);
        }

        private static IList<ModelError> Check(IProject project, Object element)
        {
            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(project);
            return Ares.ModelInfo.ModelChecks.Instance.GetErrorsForElement(element);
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

        /// <summary>
        /// Creates an image next to the images directory; returns the path
        /// relative to their common parent.
        /// </summary>
        private String CreateOutsideImage()
        {
            String outsideDir = m_ImagesDir + "_outside";
            Directory.CreateDirectory(outsideDir);
            File.WriteAllText(Path.Combine(outsideDir, "outside.jpg"), "not really an image");
            return Path.Combine(Path.GetFileName(outsideDir), "outside.jpg");
        }

        private String InImagesDir(String relativePath)
        {
            return Path.Combine(m_ImagesDir, relativePath);
        }

        private static String[] ToArray(IList<String> paths)
        {
            return new List<String>(paths).ToArray();
        }
    }
}
