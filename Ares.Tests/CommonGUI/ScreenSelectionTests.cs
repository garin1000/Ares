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

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// Which screen shows the images: only the configured one, never the
    /// primary screen, never the screen excluded for the main window.
    /// </summary>
    [TestClass]
    public class ScreenSelectionTests
    {
        private const string PrimaryName = @"\\.\DISPLAY1";
        private const string SecondName = @"\\.\DISPLAY2";

        private static readonly ScreenCandidate Primary = new ScreenCandidate(PrimaryName, new Rectangle(0, 0, 1920, 1080), true);
        private static readonly ScreenCandidate Second = new ScreenCandidate(SecondName, new Rectangle(1920, 0, 1280, 1024), false);
        private static readonly IList<ScreenCandidate> Screens = new List<ScreenCandidate> { Primary, Second };

        [TestMethod]
        public void DecodeLimit_IgnoresPrimary()
        {
            ScreenCandidate primary4K = new ScreenCandidate(PrimaryName, new Rectangle(0, 0, 3840, 2160), true);

            Assert.AreEqual(new Size(1280, 1024), ScreenSelection.DecodeLimit(new List<ScreenCandidate> { primary4K, Second }));
        }

        [TestMethod]
        public void DecodeLimit_LargestPerAxisOfTheOthers()
        {
            ScreenCandidate portrait = new ScreenCandidate(@"\\.\DISPLAY3", new Rectangle(3200, 0, 1080, 1920), false);

            Assert.AreEqual(new Size(1280, 1920), ScreenSelection.DecodeLimit(new List<ScreenCandidate> { Primary, Second, portrait }));
        }

        [TestMethod]
        public void DecodeLimit_OnlyPrimary_PrimarySize()
        {
            Assert.AreEqual(new Size(1920, 1080), ScreenSelection.DecodeLimit(new List<ScreenCandidate> { Primary }));
        }

        [TestMethod]
        public void PreviewSize_ConfiguredScreen()
        {
            ScreenCandidate third = new ScreenCandidate(@"\\.\DISPLAY3", new Rectangle(3200, 0, 1080, 1920), false);

            Assert.AreEqual(new Size(1080, 1920), ScreenSelection.PreviewSize(new List<ScreenCandidate> { Primary, Second, third }, @"\\.\display3"));
        }

        [TestMethod]
        public void PreviewSize_ConfiguredMissing_FirstOtherScreen()
        {
            Assert.AreEqual(new Size(1280, 1024), ScreenSelection.PreviewSize(Screens, @"\\.\GONE"));
        }

        [TestMethod]
        public void PreviewSize_OnlyPrimary_PrimarySize()
        {
            Assert.AreEqual(new Size(1920, 1080), ScreenSelection.PreviewSize(new List<ScreenCandidate> { Primary }, null));
        }

        [TestMethod]
        public void WindowScreen_ShownWindow_ItsScreen()
        {
            Assert.AreEqual(SecondName, ScreenSelection.WindowScreen(true, false, SecondName));
        }

        [TestMethod]
        public void WindowScreen_MinimizedWindow_None()
        {
            Assert.IsNull(ScreenSelection.WindowScreen(true, true, SecondName));
        }

        [TestMethod]
        public void WindowScreen_HiddenWindow_None()
        {
            Assert.IsNull(ScreenSelection.WindowScreen(false, false, SecondName));
        }

        [TestMethod]
        public void Primary_NotSelectable()
        {
            Assert.IsFalse(ScreenSelection.IsSelectable(Primary, null));
            Assert.IsTrue(ScreenSelection.IsSelectable(Second, null));
        }

        [TestMethod]
        public void ConfiguredAttached_Chosen()
        {
            Assert.AreSame(Second, ScreenSelection.Choose(Screens, true, SecondName, null));
        }

        [TestMethod]
        public void ConfiguredAttached_NameComparedIgnoringCase()
        {
            Assert.AreSame(Second, ScreenSelection.Choose(Screens, true, SecondName.ToLowerInvariant(), null));
        }

        [TestMethod]
        public void ConfiguredMissing_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, true, @"\\.\DISPLAY3", null));
        }

        [TestMethod]
        public void Disabled_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, false, SecondName, null));
        }

        [TestMethod]
        public void ConfiguredPrimary_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, true, PrimaryName, null));
        }

        [TestMethod]
        public void ExcludedWindowScreen_NotSelectable()
        {
            Assert.IsFalse(ScreenSelection.IsSelectable(Second, SecondName));
            Assert.IsNull(ScreenSelection.Choose(Screens, true, SecondName, SecondName));
        }

        [TestMethod]
        public void OtherScreenExcluded_ConfiguredStillChosen()
        {
            ScreenCandidate third = new ScreenCandidate(@"\\.\DISPLAY3", new Rectangle(3200, 0, 1280, 1024), false);
            IList<ScreenCandidate> screens = new List<ScreenCandidate> { Primary, Second, third };

            Assert.AreSame(Second, ScreenSelection.Choose(screens, true, SecondName, third.DeviceName));
        }

        [TestMethod]
        public void EmptyName_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, true, String.Empty, null));
            Assert.IsNull(ScreenSelection.Choose(Screens, true, null, null));
        }
    }
}
