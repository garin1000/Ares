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
using System.Drawing;
using Ares.CommonGUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The player's image display: the screen choice, the excluded screen (the
    /// one showing the Player's window), the settings and the playback switch.
    /// Fake window and screens; posts to the UI thread go into a queue the test pumps.
    /// </summary>
    [TestClass]
    public class ImageDisplayTests
    {
        private static readonly ScreenCandidate Primary = new ScreenCandidate("P", new Rectangle(0, 0, 1920, 1080), true);
        private static readonly ScreenCandidate Second = new ScreenCandidate("S", new Rectangle(1920, 0, 1280, 1024), false);
        private static readonly ScreenCandidate Third = new ScreenCandidate("T", new Rectangle(3200, 0, 800, 600), false);

        private bool m_OldEnabled;
        private string m_OldScreen;
        private UiQueue m_Ui;
        private FakeWindow m_Window;
        private int m_ScreensChangedCalls;
        private int m_Commits;
        private ImageDisplay m_Display;

        private void Run(Action test)
        {
            UiTest.Run(() =>
            {
                m_OldEnabled = Ares.Settings.Settings.Instance.ImageDisplayEnabled;
                m_OldScreen = Ares.Settings.Settings.Instance.ImageDisplayScreen;
                Ares.Settings.Settings.Instance.ImageDisplayEnabled = false;
                Ares.Settings.Settings.Instance.ImageDisplayScreen = String.Empty;
                m_Ui = new UiQueue();
                m_ScreensChangedCalls = 0;
                m_Commits = 0;
                try
                {
                    test();
                }
                finally
                {
                    if (m_Display != null)
                        m_Display.Dispose();
                    m_Display = null;
                    m_Ui.Pump();
                    Ares.Settings.Settings.Instance.ImageDisplayEnabled = m_OldEnabled;
                    Ares.Settings.Settings.Instance.ImageDisplayScreen = m_OldScreen;
                }
            });
        }

        private void CreateDisplay()
        {
            m_Window = new FakeWindow(new List<ScreenCandidate> { Primary, Second, Third });
            m_Display = new ImageDisplay(error => { }, () => m_ScreensChangedCalls++, () => m_Window, m_Ui.Post, NoImage, () => m_Commits++);
        }

        /// <summary>A controller switches the display on or off without naming the screen: the chosen one stays.</summary>
        [TestMethod]
        public void SetEnabled_KeepsTheChosenScreen()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(false, Third.Id);
                m_Commits = 0;

                m_Display.SetEnabled(true);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Display.ShownScreen == Third.Id), "not shown on the chosen screen");
                Assert.IsTrue(Ares.Settings.Settings.Instance.ImageDisplayEnabled);
                Assert.AreEqual(Third.Id, Ares.Settings.Settings.Instance.ImageDisplayScreen);
                Assert.AreEqual(1, m_Commits, "not sent to the Editor");
            });
        }

        /// <summary>A running Editor would otherwise write its older copy back (on exit or with its next sync).</summary>
        [TestMethod]
        public void SetDisplay_SentToTheEditor()
        {
            Run(() =>
            {
                CreateDisplay();

                m_Display.SetDisplay(true, Second.Id);

                Assert.AreEqual(1, m_Commits, "choice not sent to the Editor");
            });
        }

        [TestMethod]
        public void SetDisplay_AfterDispose_ImagesNotShownAgain()
        {
            Run(() =>
            {
                CreateDisplay();
                ImageDisplay display = m_Display;
                display.Dispose();
                m_Display = null;

                display.SetDisplay(true, Second.Id);

                Assert.IsFalse(Ares.Playing.PlayingModule.ImagesShown, "overlays would block with no display");
            });
        }

        /// <summary>No screen chosen: nothing can show the overlays, so they mustn't hold up their elements.</summary>
        [TestMethod]
        public void ImagesShown_NotWithoutAChosenScreen()
        {
            Run(() =>
            {
                CreateDisplay();

                m_Display.SetDisplay(true, String.Empty);
                Assert.IsFalse(Ares.Playing.PlayingModule.ImagesShown, "empty screen id");

                m_Display.SetDisplay(true, null);
                Assert.IsFalse(Ares.Playing.PlayingModule.ImagesShown, "null screen id");
            });
        }

        [TestMethod]
        public void SetDisplay_ShownOnTheChosenScreen()
        {
            Run(() =>
            {
                CreateDisplay();

                m_Display.SetDisplay(true, Second.Id);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Display.ShownScreen == Second.Id), "not shown on the chosen screen");
                Assert.AreEqual(Second.Bounds, m_Window.ShownBounds);
            });
        }

        [TestMethod]
        public void Choice_FromTheSettingsAtStart()
        {
            Run(() =>
            {
                Ares.Settings.Settings.Instance.ImageDisplayEnabled = true;
                Ares.Settings.Settings.Instance.ImageDisplayScreen = Third.Id;

                CreateDisplay();

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Display.ShownScreen == Third.Id), "settings' choice not applied at the start");
            });
        }

        [TestMethod]
        public void SetDisplay_StoredInTheSettings()
        {
            Run(() =>
            {
                CreateDisplay();

                m_Display.SetDisplay(true, Second.Id);

                Assert.IsTrue(Ares.Settings.Settings.Instance.ImageDisplayEnabled);
                Assert.AreEqual(Second.Id, Ares.Settings.Settings.Instance.ImageDisplayScreen);
            });
        }

        /// <summary>The settings may have been replaced meanwhile (settings sync with the Editor).</summary>
        [TestMethod]
        public void CopyChoiceToSettings_WritesTheCurrentChoiceAgain()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(true, Second.Id);
                Ares.Settings.Settings.Instance.ImageDisplayEnabled = false;
                Ares.Settings.Settings.Instance.ImageDisplayScreen = String.Empty;

                m_Display.CopyChoiceToSettings();

                Assert.IsTrue(Ares.Settings.Settings.Instance.ImageDisplayEnabled);
                Assert.AreEqual(Second.Id, Ares.Settings.Settings.Instance.ImageDisplayScreen);
            });
        }

        /// <summary>The player sends the settings back to the Editor only if the Editor's copy was behind.</summary>
        [TestMethod]
        public void CopyChoiceToSettings_ReportsWhetherTheSettingsWereBehind()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(true, Second.Id);

                Assert.IsFalse(m_Display.CopyChoiceToSettings(), "settings were up to date");

                Ares.Settings.Settings.Instance.ImageDisplayScreen = Third.Id;
                Assert.IsTrue(m_Display.CopyChoiceToSettings(), "other screen in the settings");

                Ares.Settings.Settings.Instance.ImageDisplayEnabled = false;
                Assert.IsTrue(m_Display.CopyChoiceToSettings(), "switched off in the settings");
                Assert.IsFalse(m_Display.CopyChoiceToSettings(), "copied already");
            });
        }

        [TestMethod]
        public void GetScreens_AllScreensWithTheChoice()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(false, Second.Id);

                ImageScreenChoice choice = m_Display.GetScreens();

                Assert.IsFalse(choice.Enabled);
                Assert.AreEqual(3, choice.Screens.Count);
                ImageScreenOption primary = Find(choice, Primary.Id);
                Assert.IsTrue(primary.IsPrimary);
                Assert.IsFalse(primary.IsSelectable, "the primary screen must not be selectable");
                ImageScreenOption second = Find(choice, Second.Id);
                Assert.AreEqual("S", second.Name);
                Assert.AreEqual(1280, second.Width);
                Assert.AreEqual(1024, second.Height);
                Assert.IsTrue(second.IsSelected, "the choice must be shown also while the display is off");
                Assert.IsFalse(Find(choice, Third.Id).IsSelected);
            });
        }

        /// <summary>An unplugged screen stays chosen; the settings page and the controllers need its id.</summary>
        [TestMethod]
        public void GetScreens_ChosenIdAlsoWhenNotAttached()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(true, "unplugged|0,0,10x10");

                ImageScreenChoice choice = m_Display.GetScreens();

                Assert.AreEqual("unplugged|0,0,10x10", choice.ScreenId);
                Assert.IsFalse(Find(choice, Second.Id).IsSelected);
            });
        }

        [TestMethod]
        public void ExcludedScreen_NotSelectableNorSelected()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(true, Second.Id);

                m_Display.SetExcludedScreen(Second.Id);

                ImageScreenOption second = Find(m_Display.GetScreens(), Second.Id);
                Assert.IsFalse(second.IsSelectable, "the excluded screen must not be selectable");
                Assert.IsFalse(second.IsSelected, "the excluded screen must not be reported as showing the images");
                Assert.IsTrue(Find(m_Display.GetScreens(), Third.Id).IsSelectable);
            });
        }

        /// <summary>The player tells the controllers only about a real change (the window moves often).</summary>
        [TestMethod]
        public void SetExcludedScreen_ReportsAChange()
        {
            Run(() =>
            {
                CreateDisplay();

                Assert.IsTrue(m_Display.SetExcludedScreen(Second.Id), "change not reported");
                Assert.IsFalse(m_Display.SetExcludedScreen(Second.Id), "same screen reported as a change");
                Assert.IsTrue(m_Display.SetExcludedScreen(null), "change to none not reported");
            });
        }

        [TestMethod]
        public void ExcludedScreen_ImagesLeaveIt()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(true, Second.Id);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Display.ShownScreen == Second.Id), "not shown on the chosen screen");

                m_Display.SetExcludedScreen(Second.Id);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Display.ShownScreen == null), "still shown on the excluded screen");
            });
        }

        [TestMethod]
        public void ExcludedScreen_KeptWhenTheChoiceChanges()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetExcludedScreen(Third.Id);

                m_Display.SetDisplay(true, Third.Id);
                m_Ui.Pump();

                Assert.IsNull(m_Display.ShownScreen, "shown on the excluded screen");
                Assert.IsFalse(m_Window.IsShown);
            });
        }

        [TestMethod]
        public void ScreensChanged_Reported()
        {
            Run(() =>
            {
                CreateDisplay();

                m_Window.ChangeScreens(new List<ScreenCandidate> { Primary, Second });

                Assert.AreEqual(1, m_ScreensChangedCalls);
                Assert.AreEqual(2, m_Display.GetScreens().Screens.Count);
            });
        }

        [TestMethod]
        public void ImagesShown_FollowsTheEnabledChoice()
        {
            Run(() =>
            {
                CreateDisplay();

                m_Display.SetDisplay(true, Second.Id);
                Assert.IsTrue(Ares.Playing.PlayingModule.ImagesShown, "enabled, but overlays won't block");

                m_Display.SetDisplay(false, Second.Id);
                Assert.IsFalse(Ares.Playing.PlayingModule.ImagesShown, "disabled, but overlays still block");
            });
        }

        /// <summary>The user's switch, not whether the screen is attached: an unplugged monitor mustn't make sequences run past overlays.</summary>
        [TestMethod]
        public void ImagesShown_AlsoWhileTheScreenIsMissing()
        {
            Run(() =>
            {
                CreateDisplay();

                m_Display.SetDisplay(true, "unplugged|0,0,10x10");

                Assert.IsTrue(Ares.Playing.PlayingModule.ImagesShown);
            });
        }

        [TestMethod]
        public void ImagesShown_FromTheSettingsAtStart()
        {
            Run(() =>
            {
                Ares.Settings.Settings.Instance.ImageDisplayEnabled = true;
                Ares.Settings.Settings.Instance.ImageDisplayScreen = Second.Id;

                CreateDisplay();

                Assert.IsTrue(Ares.Playing.PlayingModule.ImagesShown);
            });
        }

        [TestMethod]
        public void Dispose_ImagesNoLongerShown_WindowClosed()
        {
            Run(() =>
            {
                CreateDisplay();
                m_Display.SetDisplay(true, Second.Id);

                m_Display.Dispose();
                m_Ui.Pump();

                Assert.IsFalse(Ares.Playing.PlayingModule.ImagesShown);
                Assert.IsTrue(m_Window.IsClosed, "window not closed");
                m_Display = null;
            });
        }

        private static ImageScreenOption Find(ImageScreenChoice choice, string id)
        {
            foreach (ImageScreenOption screen in choice.Screens)
            {
                if (screen.Id == id)
                    return screen;
            }
            Assert.Fail("screen " + id + " missing");
            return null;
        }

        private static AvaloniaBitmap NoImage(string filePath, Size maximumSize, out string errorMessage)
        {
            errorMessage = null;
            return null;
        }
    }
}
