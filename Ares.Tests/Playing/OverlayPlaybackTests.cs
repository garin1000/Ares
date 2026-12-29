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
using System.Linq;
using System.Threading;
using Ares.Data;
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Playing
{
    /// <summary>
    /// Overlays through the real element player: an overlay stays shown, and its
    /// element keeps playing, until the element is stopped. The player is a
    /// process-wide singleton: every test stops everything it started.
    /// </summary>
    [TestClass]
    public class OverlayPlaybackTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly string ImagesDir = Path.Combine(Root, "AresTest", "Images");
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan StillRunningWait = TimeSpan.FromMilliseconds(300);

        private RecordingCallbacks m_Callbacks;
        private string m_FilePrefix;

        [TestInitialize]
        public void SetUpPlayer()
        {
            m_FilePrefix = Guid.NewGuid().ToString("N") + "_";
            m_Callbacks = new RecordingCallbacks();
            PlayingModule.SetCallbacks(m_Callbacks);
            PlayingModule.SetImageDisplay(new FakeDisplay());
            PlayingModule.SetImagesShown(true);
            PlayingModule.ElementPlayer.SetImagePath(ImagesDir);
        }

        [TestCleanup]
        public void ResetPlayer()
        {
            StopAllWithTimeout();
            PlayingModule.SetImagesShown(false);
            PlayingModule.SetImageDisplay(null);
            PlayingModule.SetCallbacks(null);
            PlayingModule.ElementPlayer.SetImagePath(String.Empty);
        }

        [TestMethod]
        public void Overlay_ShownAndElementStaysPlaying()
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);

            PlayingModule.ElementPlayer.PlayElement(map);

            AssertOverlaysEventually("map.png");
            Assert.IsFalse(m_Callbacks.WaitUntilFinished(map.Id, StillRunningWait), "overlay element finished");
        }

        [TestMethod]
        public void StopElement_RemovesOverlayAndFinishes()
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");

            PlayingModule.ElementPlayer.StopElement(map);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(map.Id, Timeout), "element did not finish");
            AssertOverlays();
            Thread.Sleep(StillRunningWait);
            Assert.AreEqual(1, m_Callbacks.FinishCount(map.Id));
        }

        [TestMethod]
        public void DelayedOverlay_StoppedDuringDelay_NeverShown() // (G)
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateImage("map.png", ImageLayer.Overlay)).FixedStartDelay = TimeSpan.FromMilliseconds(200);
            PlayingModule.ElementPlayer.PlayElement(scene);

            PlayingModule.ElementPlayer.StopElement(scene);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "element did not finish");
            Thread.Sleep(TimeSpan.FromMilliseconds(400));
            AssertOverlays();
            Assert.AreEqual(1, m_Callbacks.FinishCount(scene.Id));
        }

        [TestMethod]
        public void HiddenOwnerStoppedTwice_FinishesOnce() // (G)
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");
            IImageEffect tavern = CreateImage("tavern.jpg", ImageLayer.Background);
            tavern.HidesOverlays = true;

            PlayingModule.ElementPlayer.PlayElement(tavern);
            PlayingModule.ElementPlayer.StopElement(map);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(map.Id, Timeout), "overlay element not stopped");
            Thread.Sleep(StillRunningWait);
            Assert.AreEqual(1, m_Callbacks.FinishCount(map.Id));
            AssertOverlays();
        }

        [TestMethod]
        public void ImagesNotShown_OverlaySkippedAndSequenceContinues()
        {
            PlayingModule.SetImagesShown(false);
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateImage("map.png", ImageLayer.Overlay));
            scene.AddElement(CreateImage("after.jpg", ImageLayer.Background));

            PlayAndWaitUntilFinished(scene);

            Assert.AreEqual(PathOf("after.jpg"), BackgroundPath());
            AssertOverlays();
            Assert.AreEqual(0, m_Callbacks.Errors.Count);
        }

        [TestMethod]
        public void ImagesNotShownWithoutDisplay_OverlaySkipped()
        {
            PlayingModule.SetImagesShown(false);
            PlayingModule.SetImageDisplay(null);
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);

            PlayAndWaitUntilFinished(map);

            AssertOverlays();
        }

        [TestMethod]
        public void ImagesSwitchedOffWhileOverlayShown_OverlayRemovedAndSequenceContinues()
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateImage("map.png", ImageLayer.Overlay));
            scene.AddElement(CreateImage("after.jpg", ImageLayer.Background));
            PlayingModule.ElementPlayer.PlayElement(scene);
            AssertOverlaysEventually("map.png");

            PlayingModule.SetImagesShown(false);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "sequence still blocked by the invisible overlay");
            AssertOverlays();
        }

        [TestMethod]
        public void ImagesShownWithoutDisplay_OverlayStillBlocks()
        {
            // the Editor with its preview closed
            PlayingModule.SetImageDisplay(null);
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);

            PlayingModule.ElementPlayer.PlayElement(map);

            AssertOverlaysEventually("map.png");
            Assert.IsFalse(m_Callbacks.WaitUntilFinished(map.Id, StillRunningWait), "overlay element finished");
        }

        [TestMethod]
        public void OverlayOutsideImagesDirectory_ReportedAndSequenceContinues()
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            IImageEffect outside = CreateImage("map.png", ImageLayer.Overlay);
            outside.FilePath = @"..\" + m_FilePrefix + "map.png";
            scene.AddElement(outside);
            scene.AddElement(CreateImage("after.jpg", ImageLayer.Background));

            PlayAndWaitUntilFinished(scene);

            Assert.AreEqual(PathOf("after.jpg"), BackgroundPath());
            AssertOverlays();
            Assert.AreEqual(1, m_Callbacks.Errors.Count);
        }

        [TestMethod]
        public void InvalidOverlayPath_ReportedAndSequenceContinues()
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            IImageEffect broken = CreateImage("map.png", ImageLayer.Overlay);
            broken.FilePath = "bad|name.png";
            scene.AddElement(broken);
            scene.AddElement(CreateImage("after.jpg", ImageLayer.Background));

            PlayAndWaitUntilFinished(scene);

            Assert.AreEqual(PathOf("after.jpg"), BackgroundPath());
            AssertOverlays();
            Assert.AreEqual(1, m_Callbacks.Errors.Count);
        }

        [TestMethod]
        public void OverlayInSequence_BlocksFollowingBackground()
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateImage("map.png", ImageLayer.Overlay));
            scene.AddElement(CreateImage("after.jpg", ImageLayer.Background));

            PlayingModule.ElementPlayer.PlayElement(scene);

            AssertOverlaysEventually("map.png");
            Thread.Sleep(StillRunningWait);
            Assert.AreNotEqual(PathOf("after.jpg"), BackgroundPath(), "background after the overlay was shown");
        }

        [TestMethod]
        public void BackgroundHideOverlays_StopsOtherOverlayElements()
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");
            IImageEffect tavern = CreateImage("tavern.jpg", ImageLayer.Background);
            tavern.HidesOverlays = true;

            PlayAndWaitUntilFinished(tavern);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(map.Id, Timeout), "overlay element not stopped");
            AssertOverlays();
            Assert.AreEqual(PathOf("tavern.jpg"), BackgroundPath());
        }

        [TestMethod]
        public void BackgroundNoHide_KeepsOverlays() // (G)
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");
            IImageEffect tavern = CreateImage("tavern.jpg", ImageLayer.Background);
            tavern.HidesOverlays = false;

            PlayAndWaitUntilFinished(tavern);

            AssertOverlays("map.png");
            Assert.IsFalse(m_Callbacks.WaitUntilFinished(map.Id, StillRunningWait), "overlay element stopped");
        }

        [TestMethod]
        public void BackgroundHideOverlays_SameElementAsOverlay_BothShown_ElementKeepsRunning()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(CreateImage("map.png", ImageLayer.Overlay));
            IImageEffect tavern = CreateImage("tavern.jpg", ImageLayer.Background);
            tavern.HidesOverlays = true;
            scene.AddElement(tavern);

            PlayingModule.ElementPlayer.PlayElement(scene);

            AssertOverlaysEventually("map.png");
            Assert.IsTrue(WaitUntil(() => PathOf("tavern.jpg") == BackgroundPath()), "background not shown");
            Assert.IsFalse(m_Callbacks.WaitUntilFinished(scene.Id, StillRunningWait), "element finished");
            AssertOverlays("map.png");
        }

        [TestMethod]
        public void TwoHideBackgrounds_TriggeredTogether_NoHang()
        {
            IElement first = CreateOverlayWithHidingBackground("first");
            IElement second = CreateOverlayWithHidingBackground("second");

            Thread starter = new Thread(() =>
            {
                PlayingModule.ElementPlayer.PlayElement(first);
                PlayingModule.ElementPlayer.PlayElement(second);
                Thread.Sleep(StillRunningWait);
                PlayingModule.ElementPlayer.StopAll();
            });
            starter.IsBackground = true;
            starter.Start();

            Assert.IsTrue(starter.Join(Timeout), "playing and stopping hung");
            AssertOverlays();
        }

        [TestMethod]
        public void StopAll_RemovesOverlays_KeepsBackground()
        {
            PlayAndWaitUntilFinished(CreateImage("tavern.jpg", ImageLayer.Background));
            PlayingModule.ElementPlayer.PlayElement(CreateImage("map.png", ImageLayer.Overlay));
            AssertOverlaysEventually("map.png");

            StopAllWithTimeout();

            AssertOverlays();
            Assert.AreEqual(PathOf("tavern.jpg"), BackgroundPath());
        }

        /// <summary>
        /// StopAll on a worker thread, so that a hang fails the test instead of
        /// blocking the whole run.
        /// </summary>
        private static void StopAllWithTimeout()
        {
            RunWithTimeout(() => PlayingModule.ElementPlayer.StopAll());
        }

        private static void RunWithTimeout(Action action)
        {
            Thread worker = new Thread(() => action());
            worker.IsBackground = true;
            worker.Start();
            Assert.IsTrue(worker.Join(Timeout), "hung");
        }

        [TestMethod]
        public void StopAllExceptOverlays_KeepsOverlay_TwiceOnWorker_Returns() // (G)
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");

            RunWithTimeout(() =>
            {
                PlayingModule.ProjectPlayer.StopAllExceptOverlays();
                PlayingModule.ProjectPlayer.StopAllExceptOverlays();
            });

            AssertOverlays("map.png");
            Assert.IsFalse(m_Callbacks.WaitUntilFinished(map.Id, StillRunningWait), "overlay element finished");
        }

        [TestMethod]
        public void StopAllExceptOverlays_PendingDelayedBackground_NotShown()
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(CreateImage("map.png", ImageLayer.Overlay));
            scene.AddElement(CreateImage("after.jpg", ImageLayer.Background)).FixedStartDelay = TimeSpan.FromMilliseconds(300);
            PlayingModule.ElementPlayer.PlayElement(scene);
            AssertOverlaysEventually("map.png");

            RunWithTimeout(() => PlayingModule.ProjectPlayer.StopAllExceptOverlays());

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
            Assert.AreNotEqual(PathOf("after.jpg"), BackgroundPath(), "pending background shown");
            AssertOverlays("map.png");
            Assert.AreEqual(0, m_Callbacks.FinishCount(scene.Id));
        }

        [TestMethod]
        public void StopAllExceptOverlays_StopsElementsWithoutOverlays()
        {
            ISequentialContainer scene = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            scene.AddElement(CreateImage("after.jpg", ImageLayer.Background)).FixedStartDelay = TimeSpan.FromMilliseconds(300);
            PlayingModule.ElementPlayer.PlayElement(scene);

            RunWithTimeout(() => PlayingModule.ProjectPlayer.StopAllExceptOverlays());

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(scene.Id, Timeout), "element not stopped");
            Thread.Sleep(TimeSpan.FromMilliseconds(500));
            Assert.AreNotEqual(PathOf("after.jpg"), BackgroundPath(), "pending background shown");
        }

        [TestMethod]
        public void StopAllExceptOverlays_ThenStopElement_RemovesOverlayAndFinishesOnce()
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");
            RunWithTimeout(() => PlayingModule.ProjectPlayer.StopAllExceptOverlays());

            PlayingModule.ElementPlayer.StopElement(map);

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(map.Id, Timeout), "element did not finish");
            AssertOverlays();
            Thread.Sleep(StillRunningWait);
            Assert.AreEqual(1, m_Callbacks.FinishCount(map.Id));
        }

        [TestMethod]
        public void KeptPlayerWithDelayedMusic_StopMusic_HandsOutNoStoppedEvent()
        {
            // a set stopped event would make a later "stop music" trigger skip its element
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer("Scene");
            scene.AddElement(CreateImage("map.png", ImageLayer.Overlay));
            ISequentialBackgroundMusicList music = DataModule.ElementFactory.CreateSequentialBackgroundMusicList("Music");
            music.AddElement(DataModule.ElementFactory.CreateFileElement(m_FilePrefix + "song.mp3", Ares.Data.SoundFileType.Music)).FixedStartDelay = TimeSpan.FromSeconds(10);
            scene.AddElement(music);
            SingleElementPlayer player = new SingleElementPlayer(scene, null, finished => { }, false);
            try
            {
                player.Start(0);
                AssertOverlaysEventually("map.png");
                Thread.Sleep(StillRunningWait); // music list waits in its delay
                player.StopExceptOverlays();

                Assert.IsNull(player.StopMusic(0), "stopped event of a kept player handed out");
                Assert.IsNull(player.StopSounds(0), "stopped event of a kept player handed out");
            }
            finally
            {
                player.Stop();
            }
        }

        [TestMethod]
        public void HideAll_StopsOverlayElements_ShowsIdle()
        {
            PlayAndWaitUntilFinished(CreateImage("tavern.jpg", ImageLayer.Background));
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");

            RunWithTimeout(() => PlayingModule.ProjectPlayer.HideAllImages());

            Assert.IsTrue(m_Callbacks.WaitUntilFinished(map.Id, Timeout), "overlay element not stopped");
            AssertOverlays();
            Assert.IsNull(BackgroundPath(), "no idle image set, so nothing is shown");
        }

        [TestMethod]
        public void SetProject_ShowsIdleImage()
        {
            PlayAndWaitUntilFinished(CreateImage("tavern.jpg", ImageLayer.Background));
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            project.IdleImageFilePath = m_FilePrefix + "idle.png";
            try
            {
                PlayingModule.ProjectPlayer.SetProject(project);

                Assert.AreEqual(PathOf("idle.png"), BackgroundPath());
            }
            finally
            {
                PlayingModule.ProjectPlayer.SetProject(null);
            }
        }

        [TestMethod]
        public void ImagePathChanged_IdleImageFollows()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            project.IdleImageFilePath = "idle.png";
            try
            {
                PlayingModule.ProjectPlayer.SetProject(project);

                PlayingModule.ElementPlayer.SetImagePath(Path.Combine(Root, "AresTest", "Other"));

                Assert.AreEqual(Path.Combine(Root, "AresTest", "Other", "idle.png"), BackgroundPath());
            }
            finally
            {
                PlayingModule.ProjectPlayer.SetProject(null);
            }
        }

        [TestMethod]
        public void SetProjectNull_EmptyComposition()
        {
            PlayAndWaitUntilFinished(CreateImage("tavern.jpg", ImageLayer.Background));
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");

            PlayingModule.ProjectPlayer.SetProject(null);

            Assert.IsNull(BackgroundPath());
            AssertOverlays();
            Assert.IsTrue(m_Callbacks.WaitUntilFinished(map.Id, Timeout), "overlay element not stopped");
        }

        [TestMethod]
        public void EscapeKey_KeepsOverlay()
        {
            IImageEffect map = CreateImage("map.png", ImageLayer.Overlay);
            PlayingModule.ElementPlayer.PlayElement(map);
            AssertOverlaysEventually("map.png");

            using (Ares.Players.PlayingControl control = new Ares.Players.PlayingControl())
            {
                RunWithTimeout(() => control.KeyReceived((int)Keys.Escape));
            }

            AssertOverlays("map.png");
            Assert.IsFalse(m_Callbacks.WaitUntilFinished(map.Id, StillRunningWait), "overlay element finished");
        }

        [TestMethod]
        public void UpdateDirectories_ImagesDirectoryFromSettings()
        {
            string settingsImagesDir = Path.Combine(Root, "AresTest", "FromSettings");
            string oldImagesDir = Ares.Settings.Settings.Instance.ImagesDirectory;
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            project.IdleImageFilePath = "idle.png";
            try
            {
                PlayingModule.ProjectPlayer.SetProject(project);
                Ares.Settings.Settings.Instance.ImagesDirectory = settingsImagesDir;

                using (Ares.Players.PlayingControl control = new Ares.Players.PlayingControl())
                {
                    control.UpdateDirectories();
                }

                Assert.AreEqual(Path.Combine(settingsImagesDir, "idle.png"), BackgroundPath());
            }
            finally
            {
                Ares.Settings.Settings.Instance.ImagesDirectory = oldImagesDir;
                PlayingModule.ProjectPlayer.SetProject(null);
            }
        }

        private IElement CreateOverlayWithHidingBackground(string name)
        {
            IElementContainer<IParallelElement> scene = DataModule.ElementFactory.CreateParallelContainer(name);
            scene.AddElement(CreateImage(name + ".png", ImageLayer.Overlay));
            IImageEffect background = CreateImage(name + ".jpg", ImageLayer.Background);
            background.HidesOverlays = true;
            scene.AddElement(background);
            return scene;
        }

        private IImageEffect CreateImage(string fileName, ImageLayer layer)
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect(fileName);
            image.FilePath = m_FilePrefix + fileName;
            image.Layer = layer;
            return image;
        }

        private string PathOf(string fileName)
        {
            return Path.Combine(ImagesDir, m_FilePrefix + fileName);
        }

        private static string BackgroundPath()
        {
            ImageItem background = PlayingModule.GetImageComposition().Background;
            return background != null ? background.FilePath : null;
        }

        private static List<string> OverlayPaths()
        {
            return PlayingModule.GetImageComposition().Overlays.Select(item => item.FilePath).ToList();
        }

        private void AssertOverlaysEventually(params string[] fileNames)
        {
            List<string> expected = fileNames.Select(PathOf).ToList();
            WaitUntil(() => OverlayPaths().SequenceEqual(expected));
            AssertOverlays(fileNames);
        }

        private void AssertOverlays(params string[] fileNames)
        {
            CollectionAssert.AreEqual(fileNames.Select(PathOf).ToList(), OverlayPaths());
        }

        private static bool WaitUntil(Func<bool> condition)
        {
            DateTime end = DateTime.UtcNow + Timeout;
            while (!condition())
            {
                if (DateTime.UtcNow > end)
                    return false;
                Thread.Sleep(10);
            }
            return true;
        }

        private void PlayAndWaitUntilFinished(IElement element)
        {
            PlayingModule.ElementPlayer.PlayElement(element);
            Assert.IsTrue(m_Callbacks.WaitUntilFinished(element.Id, Timeout), "element did not finish");
        }
    }
}
