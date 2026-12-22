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
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using Ares.CommonGUI;
using Ares.Players;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The player's image display: the screen choice and the excluded screen
    /// (the one showing the WinForms Player's window). Fake screens far off
    /// the desktop, so no window appears on a real monitor.
    /// </summary>
    [TestClass]
    public class ImageDisplayTests
    {
        private const string Primary = @"\\.\FAKE1";
        private const string Second = @"\\.\FAKE2";
        private const string Third = @"\\.\FAKE3";

        private bool m_OldEnabled;
        private string m_OldScreen;
        private ImageDisplay m_Display;

        [TestInitialize]
        public void SetUp()
        {
            m_OldEnabled = Ares.Settings.Settings.Instance.ImageDisplayEnabled;
            m_OldScreen = Ares.Settings.Settings.Instance.ImageDisplayScreen;
            m_Display = new ImageDisplay(error => { }, () => { }, FakeScreens);
        }

        [TestCleanup]
        public void TearDown()
        {
            m_Display.Dispose();
            Ares.Settings.Settings.Instance.ImageDisplayEnabled = m_OldEnabled;
            Ares.Settings.Settings.Instance.ImageDisplayScreen = m_OldScreen;
        }

        [TestMethod]
        public void ExcludedScreen_NotSelectableNorSelected()
        {
            m_Display.SetDisplay(true, Second);

            m_Display.SetExcludedScreen(Second);

            ImageScreenInfo second = Find(m_Display.GetScreens(), Second);
            Assert.IsFalse(second.IsSelectable, "the excluded screen must not be selectable");
            Assert.IsFalse(second.IsSelected, "the excluded screen must not be reported as showing the images");
            Assert.IsTrue(Find(m_Display.GetScreens(), Third).IsSelectable);
        }

        [TestMethod]
        public void ExcludedScreen_ImagesLeaveIt()
        {
            m_Display.SetDisplay(true, Second);
            Assert.IsTrue(WaitUntil(() => m_Display.ShownScreen == Second), "not shown on the chosen screen");

            m_Display.SetExcludedScreen(Second);

            Assert.IsTrue(WaitUntil(() => m_Display.ShownScreen == null), "still shown on the excluded screen");
        }

        [TestMethod]
        public void ExcludedScreen_KeptWhenTheChoiceChanges()
        {
            m_Display.SetExcludedScreen(Third);

            m_Display.SetDisplay(true, Third);

            Pause(200);
            Assert.IsNull(m_Display.ShownScreen, "shown on the excluded screen");
        }

        [TestMethod]
        public void ImagesShown_FollowsTheEnabledChoice()
        {
            m_Display.SetDisplay(true, Second);
            Assert.IsTrue(Ares.Playing.PlayingModule.ImagesShown, "enabled, but overlays won't block");

            m_Display.SetDisplay(false, Second);
            Assert.IsFalse(Ares.Playing.PlayingModule.ImagesShown, "disabled, but overlays still block");
        }

        [TestMethod]
        public void ImagesShown_FromTheSettingsAtStart()
        {
            m_Display.Dispose();
            Ares.Settings.Settings.Instance.ImageDisplayEnabled = true;

            m_Display = new ImageDisplay(error => { }, () => { }, FakeScreens);

            Assert.IsTrue(Ares.Playing.PlayingModule.ImagesShown);
        }

        [TestMethod]
        public void ImagesShown_OffAfterDispose()
        {
            m_Display.SetDisplay(true, Second);

            m_Display.Dispose();

            Assert.IsFalse(Ares.Playing.PlayingModule.ImagesShown);
            m_Display = new ImageDisplay(error => { }, () => { }, FakeScreens); // for TearDown
        }

        private static ImageScreenInfo Find(ImageScreens screens, string deviceName)
        {
            foreach (ImageScreenInfo screen in screens.Screens)
            {
                if (screen.DeviceName == deviceName)
                    return screen;
            }
            Assert.Fail("screen " + deviceName + " missing");
            return null;
        }

        private static IList<ScreenCandidate> FakeScreens()
        {
            return new List<ScreenCandidate>
            {
                new ScreenCandidate(Primary, new Rectangle(0, 0, 800, 600), true),
                new ScreenCandidate(Second, new Rectangle(-20000, -20000, 320, 240), false),
                new ScreenCandidate(Third, new Rectangle(-30000, -30000, 320, 240), false),
            };
        }

        private static bool WaitUntil(Func<bool> condition)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 3000)
            {
                if (condition())
                    return true;
                Thread.Sleep(5);
            }
            return condition();
        }

        private static void Pause(int milliseconds)
        {
            Thread.Sleep(milliseconds);
        }
    }
}
