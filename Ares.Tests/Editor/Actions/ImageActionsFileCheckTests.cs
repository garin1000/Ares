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
using System.Threading;
using Ares.Data;
using Ares.Editor.Actions;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AresSettings = Ares.Settings.Settings;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// Image actions re-run the file checks, so the error window doesn't keep
    /// stale image errors. The checks run asynchronously and report through
    /// a synchronization context, which the tests provide. ModelChecks expects
    /// the Editor's UI context (its bookkeeping isn't thread-safe otherwise),
    /// so each test runs only one checked action and waits for it.
    /// </summary>
    [TestClass]
    public class ImageActionsFileCheckTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private String m_ImagesDir;
        private String m_OldImagesDir;
        private SynchronizationContext m_OldContext;

        [TestInitialize]
        public void SetUp()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            m_OldContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new SynchronizationContext());
            m_ImagesDir = Path.Combine(Path.GetTempPath(), "AresImageActionsFileCheckTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_ImagesDir);
            File.WriteAllText(Path.Combine(m_ImagesDir, "idle.png"), "not really an image");
            m_OldImagesDir = AresSettings.Instance.ImagesDirectory;
            AresSettings.Instance.ImagesDirectory = m_ImagesDir;
        }

        [TestCleanup]
        public void TearDown()
        {
            AresSettings.Instance.ImagesDirectory = m_OldImagesDir;
            SynchronizationContext.SetSynchronizationContext(m_OldContext);
            Directory.Delete(m_ImagesDir, true);
        }

        [TestMethod]
        public void SetIdleImage_RechecksFiles()
        {
            IProject project = CreateProject(null);
            project.IdleImageFilePath = "missing.png";
            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(project);
            Assert.AreEqual(1, ErrorCount(project), "precondition");

            RunAndWaitForChecks(() => Ares.Editor.Actions.Actions.Instance.AddNew(new SetProjectIdleImageAction(project, "idle.png"), project));

            Assert.AreEqual(0, ErrorCount(project));
        }

        [TestMethod]
        public void UndoSetIdleImage_RechecksFiles()
        {
            IProject project = CreateProject(null);
            project.IdleImageFilePath = "missing.png";
            // without a project: no check yet (one checked action per test, see the class comment)
            Ares.Editor.Actions.Actions.Instance.AddNew(new SetProjectIdleImageAction(project, "idle.png"), null);
            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(project);
            Assert.AreEqual(0, ErrorCount(project), "precondition");

            RunAndWaitForChecks(() => Ares.Editor.Actions.Actions.Instance.Undo(project));

            Assert.AreEqual(1, ErrorCount(project));
        }

        [TestMethod]
        public void ImageEffectChange_RechecksFiles()
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Image");
            IProject project = CreateProject(image);
            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(project);
            Assert.AreEqual(1, ErrorCount(image), "precondition");

            RunAndWaitForChecks(() => Ares.Editor.Actions.Actions.Instance.AddNew(
                new ImageEffectChangeAction(image, "idle.png", ImageLayer.Background, ImageFitMode.Fit, 100, false), project));

            Assert.AreEqual(0, ErrorCount(image));
        }

        [TestMethod]
        public void ImageEffectChange_SameFile_NoCheck()
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Image");
            image.FilePath = "idle.png";
            IProject project = CreateProject(image);

            // a spinner sends one change per step: each would check all files of the project
            AssertNoChecks(() => Ares.Editor.Actions.Actions.Instance.AddNew(
                new ImageEffectChangeAction(image, "idle.png", ImageLayer.Overlay, ImageFitMode.Fit, 40, false), project));
        }

        private static void AssertNoChecks(System.Action action)
        {
            using (ManualResetEvent updated = new ManualResetEvent(false))
            {
                EventHandler<EventArgs> handler = (sender, e) => updated.Set();
                Ares.ModelInfo.ModelChecks.Instance.ErrorsUpdated += handler;
                try
                {
                    action();
                    Assert.IsFalse(updated.WaitOne(TimeSpan.FromMilliseconds(500)), "file checks run");
                }
                finally
                {
                    Ares.ModelInfo.ModelChecks.Instance.ErrorsUpdated -= handler;
                }
            }
        }

        private static void RunAndWaitForChecks(System.Action action)
        {
            using (ManualResetEvent updated = new ManualResetEvent(false))
            {
                EventHandler<EventArgs> handler = (sender, e) => updated.Set();
                Ares.ModelInfo.ModelChecks.Instance.ErrorsUpdated += handler;
                try
                {
                    action();
                    Assert.IsTrue(updated.WaitOne(Timeout), "file checks not run");
                }
                finally
                {
                    Ares.ModelInfo.ModelChecks.Instance.ErrorsUpdated -= handler;
                }
            }
        }

        private static int ErrorCount(Object element)
        {
            return Ares.ModelInfo.ModelChecks.Instance.GetErrorsForElement(element).Count;
        }

        private static IProject CreateProject(IElement startElement)
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            IMode mode = project.AddMode("Mode");
            if (startElement != null)
            {
                mode.AddElement(DataModule.ElementFactory.CreateModeElement(startElement.Title, startElement));
            }
            return project;
        }
    }
}
