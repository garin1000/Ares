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
using System.Threading;
using Ares.Data;
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Playing
{
    /// <summary>
    /// Plays image-only elements through the real player. Image elements never
    /// reach BASS, so no audio device is needed. The player is a process-wide
    /// singleton: every test resets the parts it touches.
    /// </summary>
    [TestClass]
    public class ImagePlaybackTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly string ImagesDir = Path.Combine(Root, "AresTest", "Images");
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

        private RecordingCallbacks m_Callbacks;
        private FakeDisplay m_Display;
        private string m_FilePrefix;

        [TestInitialize]
        public void SetUpPlayer()
        {
            // the composition outlives each test: unique names keep a background
            // left over from an earlier test from satisfying an assertion
            m_FilePrefix = Guid.NewGuid().ToString("N") + "_";
            m_Callbacks = new RecordingCallbacks();
            m_Display = new FakeDisplay();
            PlayingModule.SetCallbacks(m_Callbacks);
            PlayingModule.SetImageDisplay(m_Display);
            PlayingModule.ElementPlayer.SetImagePath(ImagesDir);
        }

        [TestCleanup]
        public void ResetPlayer()
        {
            PlayingModule.SetImageDisplay(null);
            PlayingModule.SetCallbacks(null);
            PlayingModule.ElementPlayer.SetImagePath(String.Empty);
        }

        [TestMethod]
        public void Background_ShownAndElementFinishes()
        {
            IImageEffect tavern = CreateBackground("tavern.jpg");
            tavern.FitMode = ImageFitMode.Fill;

            PlayAndWaitUntilFinished(tavern);

            Assert.IsTrue(m_Display.ChangeCount > 0, "display not notified");
            ImageItem background = AssertBackground("tavern.jpg");
            Assert.AreEqual(ImageFitMode.Fill, background.FitMode);
        }

        [TestMethod]
        public void ImageInSequence_FollowingElementIsReached()
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateBackground("first.jpg"));
            scene.AddElement(CreateBackground("second.jpg"));

            PlayAndWaitUntilFinished(scene);

            AssertBackground("second.jpg");
        }

        [TestMethod]
        public void DisplayThrows_ErrorReportedAndPlaybackContinues()
        {
            m_Display.ThrowOnChange = true;
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateBackground("first.jpg"));
            scene.AddElement(CreateBackground("second.jpg"));

            PlayAndWaitUntilFinished(scene);

            AssertBackground("second.jpg");
            Assert.IsTrue(m_Callbacks.Errors.Count > 0, "error not reported");
        }

        [TestMethod]
        public void InvalidPathCharacters_ErrorReportedAndPlaybackContinues()
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateBackground("bad\0name.jpg")); // invalid on every platform
            scene.AddElement(CreateBackground("second.jpg"));

            PlayAndWaitUntilFinished(scene);

            AssertBackground("second.jpg");
            Assert.IsTrue(m_Callbacks.Errors.Count > 0, "error not reported");
        }

        [TestMethod]
        public void RootedPath_RefusedAndReported()
        {
            AssertPathRefused(Path.Combine(Root, "Windows", m_FilePrefix + "outside.jpg"));
        }

        [TestMethod]
        public void PathLeavingImagesDirectory_RefusedAndReported()
        {
            AssertPathRefused(@"..\" + m_FilePrefix + "outside.jpg");
        }

        private void AssertPathRefused(string filePath)
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateBackground("first.jpg"));
            IImageEffect outside = DataModule.ElementFactory.CreateImageEffect("Outside");
            outside.FilePath = filePath;
            scene.AddElement(outside);

            PlayAndWaitUntilFinished(scene);

            AssertBackground("first.jpg");
            Assert.IsTrue(m_Callbacks.Errors.Count > 0, "error not reported");
        }

        [TestMethod]
        public void NoDisplay_BackgroundStillTracked()
        {
            PlayingModule.SetImageDisplay(null);

            PlayAndWaitUntilFinished(CreateBackground("tavern.jpg"));

            AssertBackground("tavern.jpg");
            Assert.AreEqual(0, m_Callbacks.Errors.Count);
        }

        [TestMethod]
        public void RepeatedImageWithoutDelay_ShownOnce()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(CreateBackground("tavern.jpg")).RepeatCount = 3;

            PlayAndWaitUntilFinished(scene);

            AssertBackground("tavern.jpg");
            Assert.AreEqual(1, m_Display.ChangeCount);
        }

        [TestMethod]
        public void InfinitelyRepeatedImageSequenceWithoutDelay_Finishes()
        {
            ISequentialContainer images = DataModule.ElementFactory.CreateSequentialContainer("Images");
            images.AddElement(CreateBackground("first.jpg"));
            images.AddElement(CreateBackground("second.jpg"));
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(images).RepeatCount = -1;

            PlayAndWaitUntilFinished(scene);

            AssertBackground("second.jpg");
        }

        [TestMethod]
        public void RepeatedImageWithIntermediateDelay_ShownEachTime()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            IParallelElement repeated = scene.AddElement(CreateBackground("tavern.jpg"));
            repeated.RepeatCount = 2;
            repeated.FixedIntermediateDelay = TimeSpan.FromMilliseconds(10);

            PlayAndWaitUntilFinished(scene);

            Assert.AreEqual(2, m_Display.ChangeCount);
        }

        [TestMethod]
        public void ImageAndLinkToMissingElement_OnlyInstantContent()
        {
            // the player skips such a link at once: a repeat without delay must not keep running
            ISequentialContainer images = DataModule.ElementFactory.CreateSequentialContainer("Images");
            images.AddElement(CreateBackground("tavern.jpg"));
            IElement deleted = DataModule.ElementFactory.CreateSequentialContainer("Deleted");
            images.AddElement(DataModule.ElementFactory.CreateReferenceElement(deleted.Id));
            DataModule.ElementRepository.DeleteElement(deleted.Id);

            Assert.IsTrue(ElementPlayer.HasOnlyInstantContent(images));
        }

        [TestMethod]
        public void ImageAndLinkToItsOwnContainer_OnlyInstantContent()
        {
            // the player skips a link that starts its own container again (old projects can hold one)
            ISequentialContainer images = DataModule.ElementFactory.CreateSequentialContainer("Images");
            images.AddElement(CreateBackground("tavern.jpg"));
            images.AddElement(DataModule.ElementFactory.CreateReferenceElement(images.Id));

            Assert.IsTrue(ElementPlayer.HasOnlyInstantContent(images));
        }

        [TestMethod]
        public void InfinitelyRepeatedImageWithLinkToMissingElement_Finishes()
        {
            ISequentialContainer images = DataModule.ElementFactory.CreateSequentialContainer("Images");
            images.AddElement(CreateBackground("tavern.jpg"));
            IElement deleted = DataModule.ElementFactory.CreateSequentialContainer("Deleted");
            images.AddElement(DataModule.ElementFactory.CreateReferenceElement(deleted.Id));
            DataModule.ElementRepository.DeleteElement(deleted.Id);
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(images).RepeatCount = -1;

            PlayAndWaitUntilFinished(scene);

            AssertBackground("tavern.jpg");
        }

        [TestMethod]
        public void InfinitelyRepeatedImageWithLinkToItsOwnContainer_Finishes()
        {
            ISequentialContainer images = DataModule.ElementFactory.CreateSequentialContainer("Images");
            images.AddElement(CreateBackground("tavern.jpg"));
            images.AddElement(DataModule.ElementFactory.CreateReferenceElement(images.Id));
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(images).RepeatCount = -1;

            PlayAndWaitUntilFinished(scene);

            AssertBackground("tavern.jpg");
        }

        [TestMethod]
        public void ImageAndLinkToImage_OnlyInstantContent()
        {
            ISequentialContainer images = DataModule.ElementFactory.CreateSequentialContainer("Images");
            images.AddElement(DataModule.ElementFactory.CreateReferenceElement(CreateBackground("tavern.jpg").Id));

            Assert.IsTrue(ElementPlayer.HasOnlyInstantContent(images));
        }

        private ImageItem AssertBackground(string fileName)
        {
            ImageItem background = PlayingModule.GetImageComposition().Background;
            Assert.IsNotNull(background, "no background shown");
            Assert.AreEqual(Path.Combine(ImagesDir, m_FilePrefix + fileName), background.FilePath);
            return background;
        }

        private IImageEffect CreateBackground(string fileName)
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect(fileName);
            image.FilePath = m_FilePrefix + fileName;
            return image;
        }

        private void PlayAndWaitUntilFinished(IElement element)
        {
            PlayingModule.ElementPlayer.PlayElement(element);
            Assert.IsTrue(m_Callbacks.WaitUntilFinished(element.Id, Timeout), "element did not finish");
        }
    }
}
