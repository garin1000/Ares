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
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Data
{
    /// <summary>
    /// The project's idle image (shown while no background is): model and file.
    /// </summary>
    [TestClass]
    public class ProjectIdleImageTests
    {
        private string m_TempDir;

        [TestInitialize]
        public void SetUp()
        {
            m_TempDir = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_TempDir);
        }

        [TestCleanup]
        public void TearDown()
        {
            if (Directory.Exists(m_TempDir))
                Directory.Delete(m_TempDir, true);
        }

        [TestMethod]
        public void Project_IdleImage_DefaultsEmpty()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");

            Assert.AreEqual(String.Empty, project.IdleImageFilePath);
        }

        [TestMethod]
        public void SetNull_GivesEmpty()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");

            project.IdleImageFilePath = null;

            Assert.AreEqual(String.Empty, project.IdleImageFilePath);
        }

        [TestMethod]
        public void SaveLoad_RoundTripsIdleImage()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            project.IdleImageFilePath = @"Title\start.png";

            IProject loaded = SaveAndLoad(project);

            Assert.AreEqual(@"Title\start.png", loaded.IdleImageFilePath);
        }

        [TestMethod]
        public void Load_WithoutIdleImage_Defaults()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");

            IProject loaded = SaveAndLoad(project);

            Assert.AreEqual(String.Empty, loaded.IdleImageFilePath);
        }

        [TestMethod]
        public void NoIdleImage_NotWrittenToFile() // files stay as before for older versions
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            string fileName = Path.Combine(m_TempDir, "test.ares");

            DataModule.ProjectManager.SaveProject(project, fileName);

            StringAssert.DoesNotMatch(File.ReadAllText(fileName), new System.Text.RegularExpressions.Regex("IdleImage"));
        }

        private IProject SaveAndLoad(IProject project)
        {
            string fileName = Path.Combine(m_TempDir, "test.ares");
            DataModule.ProjectManager.SaveProject(project, fileName);
            return DataModule.ProjectManager.LoadProject(fileName);
        }
    }
}
