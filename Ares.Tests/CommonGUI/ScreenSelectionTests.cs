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
    /// A screen is identified by its name and bounds; name and size still
    /// find it after the screens were rearranged, if they are unique.
    /// </summary>
    [TestClass]
    public class ScreenSelectionTests
    {
        private static readonly ScreenCandidate Primary = new ScreenCandidate("Laptop", new Rectangle(0, 0, 1920, 1080), true);
        private static readonly ScreenCandidate Second = new ScreenCandidate("Beamer", new Rectangle(1920, 0, 1280, 1024), false);
        private static readonly IList<ScreenCandidate> Screens = new List<ScreenCandidate> { Primary, Second };

        [TestMethod]
        public void Id_NameAndBounds()
        {
            Assert.AreEqual("Beamer|1920,0,1280x1024", Second.Id);
            Assert.AreEqual("|-1280,0,1280x1024", new ScreenCandidate(null, new Rectangle(-1280, 0, 1280, 1024), false).Id);
        }

        [TestMethod]
        public void DecodeLimit_IgnoresPrimary()
        {
            ScreenCandidate primary4K = new ScreenCandidate("Laptop", new Rectangle(0, 0, 3840, 2160), true);

            Assert.AreEqual(new Size(1280, 1024), ScreenSelection.DecodeLimit(new List<ScreenCandidate> { primary4K, Second }));
        }

        [TestMethod]
        public void DecodeLimit_LargestPerAxisOfTheOthers()
        {
            ScreenCandidate portrait = new ScreenCandidate("Portrait", new Rectangle(3200, 0, 1080, 1920), false);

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
            ScreenCandidate third = new ScreenCandidate("Portrait", new Rectangle(3200, 0, 1080, 1920), false);

            Assert.AreEqual(new Size(1080, 1920), ScreenSelection.PreviewSize(new List<ScreenCandidate> { Primary, Second, third }, third.Id));
        }

        [TestMethod]
        public void PreviewSize_ConfiguredMissing_FirstOtherScreen()
        {
            Assert.AreEqual(new Size(1280, 1024), ScreenSelection.PreviewSize(Screens, "Gone|0,0,800x600"));
        }

        [TestMethod]
        public void PreviewSize_OnlyPrimary_PrimarySize()
        {
            Assert.AreEqual(new Size(1920, 1080), ScreenSelection.PreviewSize(new List<ScreenCandidate> { Primary }, null));
        }

        [TestMethod]
        public void WindowScreen_ShownWindow_ItsScreen()
        {
            Assert.AreEqual(Second.Id, ScreenSelection.WindowScreen(true, false, Second.Id));
        }

        [TestMethod]
        public void WindowScreen_MinimizedWindow_None()
        {
            Assert.IsNull(ScreenSelection.WindowScreen(true, true, Second.Id));
        }

        [TestMethod]
        public void WindowScreen_HiddenWindow_None()
        {
            Assert.IsNull(ScreenSelection.WindowScreen(false, false, Second.Id));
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
            Assert.AreSame(Second, ScreenSelection.Choose(Screens, true, Second.Id, null));
        }

        [TestMethod]
        public void ConfiguredAttached_NameComparedIgnoringCase()
        {
            Assert.AreSame(Second, ScreenSelection.Choose(Screens, true, Second.Id.ToUpperInvariant(), null));
        }

        [TestMethod]
        public void ConfiguredMoved_UniqueName_Chosen()
        {
            // the screens were rearranged: the beamer is now left of the laptop
            ScreenCandidate moved = new ScreenCandidate("Beamer", new Rectangle(-1280, 0, 1280, 1024), false);

            Assert.AreSame(moved, ScreenSelection.Choose(new List<ScreenCandidate> { Primary, moved }, true, Second.Id, null));
        }

        [TestMethod]
        public void ConfiguredMoved_UniqueNameButOtherSize_None()
        {
            // a name may be a device name the system hands out again ("\\.\DISPLAY3"):
            // a screen of another size is taken for another monitor
            ScreenCandidate other = new ScreenCandidate("Beamer", new Rectangle(-1920, 0, 1920, 1080), false);

            Assert.IsNull(ScreenSelection.Choose(new List<ScreenCandidate> { Primary, other }, true, Second.Id, null));
        }

        [TestMethod]
        public void ConfiguredMovedOntoTheWindowScreen_None()
        {
            ScreenCandidate moved = new ScreenCandidate("Beamer", new Rectangle(-1280, 0, 1280, 1024), false);

            Assert.IsNull(ScreenSelection.Choose(new List<ScreenCandidate> { Primary, moved }, true, Second.Id, moved.Id));
        }

        [TestMethod]
        public void NameWithSeparator_Found()
        {
            ScreenCandidate odd = new ScreenCandidate("A|B", new Rectangle(1920, 0, 1280, 1024), false);
            ScreenCandidate moved = new ScreenCandidate("A|B", new Rectangle(-1280, 0, 1280, 1024), false);

            Assert.AreSame(moved, ScreenSelection.Choose(new List<ScreenCandidate> { Primary, moved }, true, odd.Id, null));
        }

        [TestMethod]
        public void NoScreens_NothingChosen()
        {
            IList<ScreenCandidate> none = new List<ScreenCandidate>();

            Assert.IsNull(ScreenSelection.Choose(none, true, Second.Id, null));
            Assert.AreEqual(Size.Empty, ScreenSelection.PreviewSize(none, Second.Id));
            Assert.AreEqual(Size.Empty, ScreenSelection.DecodeLimit(none));
        }

        [TestMethod]
        public void NoScreenReportsPrimary_ScreenAtOriginIsPrimary()
        {
            // e.g. X11 without a primary output: the main screen must still never be chosen
            IList<ScreenCandidate> screens = ScreenCandidate.WithPrimary(new List<ScreenCandidate>
            {
                new ScreenCandidate("HDMI-1", new Rectangle(1920, 0, 1280, 1024), false),
                new ScreenCandidate("eDP-1", new Rectangle(0, 0, 1920, 1080), false),
            });

            Assert.IsFalse(screens[0].IsPrimary);
            Assert.IsTrue(screens[1].IsPrimary);
        }

        [TestMethod]
        public void NoScreenReportsPrimaryNoneAtOrigin_FirstIsPrimary()
        {
            IList<ScreenCandidate> screens = ScreenCandidate.WithPrimary(new List<ScreenCandidate>
            {
                new ScreenCandidate("A", new Rectangle(100, 0, 1920, 1080), false),
                new ScreenCandidate("B", new Rectangle(2020, 0, 1280, 1024), false),
            });

            Assert.IsTrue(screens[0].IsPrimary);
            Assert.IsFalse(screens[1].IsPrimary);
        }

        [TestMethod]
        public void OneScreenReportsPrimary_Unchanged()
        {
            IList<ScreenCandidate> screens = ScreenCandidate.WithPrimary(new List<ScreenCandidate> { Second, Primary });

            Assert.AreSame(Second, screens[0]);
            Assert.AreSame(Primary, screens[1]);
        }

        [TestMethod]
        public void TwoScreensWithTheSameName_BoundsDecide()
        {
            ScreenCandidate left = new ScreenCandidate("Monitor", new Rectangle(-1920, 0, 1920, 1080), false);
            ScreenCandidate right = new ScreenCandidate("Monitor", new Rectangle(1920, 0, 1920, 1080), false);
            IList<ScreenCandidate> screens = new List<ScreenCandidate> { Primary, left, right };

            Assert.AreSame(right, ScreenSelection.Choose(screens, true, right.Id, null));
        }

        [TestMethod]
        public void TwoScreensWithTheSameName_Moved_None()
        {
            // which of the two was meant can't be told any more
            ScreenCandidate left = new ScreenCandidate("Monitor", new Rectangle(-1920, 0, 1920, 1080), false);
            ScreenCandidate right = new ScreenCandidate("Monitor", new Rectangle(1920, 0, 1920, 1080), false);
            IList<ScreenCandidate> screens = new List<ScreenCandidate> { Primary, left, right };

            Assert.IsNull(ScreenSelection.Choose(screens, true, "Monitor|3840,0,1920x1080", null));
        }

        [TestMethod]
        public void ConfiguredMissing_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, true, "Portrait|3200,0,1080x1920", null));
        }

        [TestMethod]
        public void Disabled_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, false, Second.Id, null));
        }

        [TestMethod]
        public void ConfiguredPrimary_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, true, Primary.Id, null));
        }

        [TestMethod]
        public void ConfiguredMovedOntoPrimaryName_None()
        {
            // only the primary screen has the configured name now: never chosen
            Assert.IsNull(ScreenSelection.Choose(Screens, true, "Laptop|1920,0,1920x1080", null));
        }

        [TestMethod]
        public void ExcludedWindowScreen_NotSelectable()
        {
            Assert.IsFalse(ScreenSelection.IsSelectable(Second, Second.Id));
            Assert.IsNull(ScreenSelection.Choose(Screens, true, Second.Id, Second.Id));
        }

        [TestMethod]
        public void OtherScreenExcluded_ConfiguredStillChosen()
        {
            ScreenCandidate third = new ScreenCandidate("Portrait", new Rectangle(3200, 0, 1280, 1024), false);
            IList<ScreenCandidate> screens = new List<ScreenCandidate> { Primary, Second, third };

            Assert.AreSame(Second, ScreenSelection.Choose(screens, true, Second.Id, third.Id));
        }

        [TestMethod]
        public void EmptyName_None()
        {
            Assert.IsNull(ScreenSelection.Choose(Screens, true, String.Empty, null));
            Assert.IsNull(ScreenSelection.Choose(Screens, true, null, null));
        }
    }
}
