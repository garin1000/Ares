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
    /// Setting the project's idle image is undoable.
    /// </summary>
    [TestClass]
    public class SetProjectIdleImageActionTests
    {
        // Do/Undo/Redo get no project here, so no file checks start (they're
        // covered by ImageActionsFileCheckTests).
        [TestInitialize]
        public void ResetActions()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
        }

        [TestMethod]
        public void Do_SetsIdleImage()
        {
            IProject project = CreateProject(@"old\idle.png");

            Ares.Editor.Actions.Actions.Instance.AddNew(new SetProjectIdleImageAction(project, @"new\start.jpg"), null);

            Assert.AreEqual(@"new\start.jpg", project.IdleImageFilePath);
        }

        [TestMethod]
        public void Undo_RestoresIdleImage()
        {
            IProject project = CreateProject(@"old\idle.png");
            Ares.Editor.Actions.Actions.Instance.AddNew(new SetProjectIdleImageAction(project, String.Empty), null);

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Assert.AreEqual(@"old\idle.png", project.IdleImageFilePath);
        }

        [TestMethod]
        public void Redo_SetsIdleImageAgain()
        {
            IProject project = CreateProject(String.Empty);
            Ares.Editor.Actions.Actions.Instance.AddNew(new SetProjectIdleImageAction(project, @"new\start.jpg"), null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Ares.Editor.Actions.Actions.Instance.Redo(null);

            Assert.AreEqual(@"new\start.jpg", project.IdleImageFilePath);
        }

        [TestMethod]
        public void IsChange_OtherImage_True()
        {
            Assert.IsTrue(SetProjectIdleImageAction.IsChange(CreateProject(@"old\idle.png"), @"new\start.jpg"));
        }

        [TestMethod]
        public void IsChange_SameImage_False()
        {
            Assert.IsFalse(SetProjectIdleImageAction.IsChange(CreateProject(@"old\idle.png"), @"old\idle.png"));
        }

        [TestMethod]
        public void IsChange_RemoveWithoutIdleImage_False()
        {
            Assert.IsFalse(SetProjectIdleImageAction.IsChange(CreateProject(String.Empty), String.Empty));
        }

        private static IProject CreateProject(String idleImage)
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            project.IdleImageFilePath = idleImage;
            return project;
        }
    }
}
