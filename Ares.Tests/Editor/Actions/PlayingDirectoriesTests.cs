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
using Ares.Playing;
using Ares.Tests.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// The Editor plays image elements from the images directory of the settings.
    /// </summary>
    [TestClass]
    public class PlayingDirectoriesTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

        private RecordingCallbacks m_Callbacks;
        private FakeDisplay m_Display;

        [TestInitialize]
        public void SetUpPlayer()
        {
            // the Editor's player registers itself as callbacks: replace them afterwards
            Ares.Editor.Actions.Playing playing = Ares.Editor.Actions.Playing.Instance;
            m_Callbacks = new RecordingCallbacks();
            m_Display = new FakeDisplay();
            PlayingModule.SetCallbacks(m_Callbacks);
            PlayingModule.SetImageDisplay(m_Display);
        }

        [TestCleanup]
        public void ResetPlayer()
        {
            PlayingModule.SetImageDisplay(null);
            PlayingModule.SetCallbacks(null);
            PlayingModule.ElementPlayer.SetImagePath(String.Empty);
        }

        [TestMethod]
        public void SetDirectories_ImagesPlayedFromTheImagesDirectory()
        {
            string imagesDir = Path.Combine(Root, "AresTest", "EditorImages");
            string fileName = Guid.NewGuid().ToString("N") + ".jpg";
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect("Image");
            image.FilePath = fileName;

            Ares.Editor.Actions.Playing.Instance.SetDirectories(Path.Combine(Root, "AresTest", "Music"),
                Path.Combine(Root, "AresTest", "Sounds"), imagesDir);
            PlayingModule.ElementPlayer.PlayElement(image);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(image.Id, Timeout), "element did not finish");
            ImageItem background = PlayingModule.GetImageComposition().Background;
            Assert.IsNotNull(background, "no background shown");
            Assert.AreEqual(Path.Combine(imagesDir, fileName), background.FilePath);
        }
    }
}
