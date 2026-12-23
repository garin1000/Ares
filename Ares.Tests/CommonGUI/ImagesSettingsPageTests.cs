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
using System.Windows.Forms;
using Ares.CommonGUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The images settings page of the WinForms Player: the screen choice.
    /// The images directory is on the general page (SettingsDialogTests).
    /// </summary>
    [TestClass]
    public class ImagesSettingsPageTests
    {
        private const string Primary = @"\\.\FAKE1";
        private const string Second = @"\\.\FAKE2";
        private const string Third = @"\\.\FAKE3";

        private static readonly IList<ScreenCandidate> Screens = new List<ScreenCandidate>
        {
            new ScreenCandidate(Primary, new Rectangle(0, 0, 1920, 1080), true),
            new ScreenCandidate(Second, new Rectangle(1920, 0, 1280, 1024), false),
            new ScreenCandidate(Third, new Rectangle(3200, 0, 800, 600), false),
        };

        private Ares.Settings.Settings m_Settings;
        private bool m_OldEnabled;
        private string m_OldScreen;
        private string m_OldDirectory;

        [TestInitialize]
        public void SetUp()
        {
            m_Settings = Ares.Settings.Settings.Instance;
            m_OldEnabled = m_Settings.ImageDisplayEnabled;
            m_OldScreen = m_Settings.ImageDisplayScreen;
            m_OldDirectory = m_Settings.ImagesDirectory;
        }

        [TestCleanup]
        public void TearDown()
        {
            m_Settings.ImageDisplayEnabled = m_OldEnabled;
            m_Settings.ImageDisplayScreen = m_OldScreen;
            m_Settings.ImagesDirectory = m_OldDirectory;
        }

        [TestMethod]
        public void ListsOnlySelectableScreens()
        {
            ImagesSettingsPage page = new ImagesSettingsPage(m_Settings, Screens, Third);

            ComboBox screens = Find<ComboBox>(page);
            Assert.AreEqual(1, screens.Items.Count, "the primary and the excluded screen must not be offered");
            StringAssert.Contains(screens.Items[0].ToString(), Second);
            StringAssert.Contains(screens.Items[0].ToString(), "1280");
        }

        [TestMethod]
        public void ConfiguredScreen_PreselectedAndKept()
        {
            m_Settings.ImageDisplayEnabled = true;
            m_Settings.ImageDisplayScreen = Third;
            ImagesSettingsPage page = new ImagesSettingsPage(m_Settings, Screens, null);
            Assert.IsTrue(Find<CheckBox>(page).Checked, "enabled state not shown");
            StringAssert.Contains(Find<ComboBox>(page).SelectedItem.ToString(), Third);

            page.OnConfirm();

            Assert.IsTrue(m_Settings.ImageDisplayEnabled);
            Assert.AreEqual(Third, m_Settings.ImageDisplayScreen);
        }

        [TestMethod]
        public void ConfiguredScreenNotAttached_KeptOnConfirm() // (G)
        {
            m_Settings.ImageDisplayEnabled = true;
            m_Settings.ImageDisplayScreen = @"\\.\GONE";
            ImagesSettingsPage page = new ImagesSettingsPage(m_Settings, Screens, null);

            page.OnConfirm();

            Assert.AreEqual(@"\\.\GONE", m_Settings.ImageDisplayScreen, "an unplugged screen must stay configured");
        }

        [TestMethod]
        public void ChangedChoice_StoredOnConfirm()
        {
            m_Settings.ImageDisplayEnabled = true;
            m_Settings.ImageDisplayScreen = Second;
            ImagesSettingsPage page = new ImagesSettingsPage(m_Settings, Screens, null);
            ComboBox screens = Find<ComboBox>(page);
            screens.SelectedIndex = IndexOf(screens, Third);
            Find<CheckBox>(page).Checked = false;

            page.OnConfirm();

            Assert.IsFalse(m_Settings.ImageDisplayEnabled);
            Assert.AreEqual(Third, m_Settings.ImageDisplayScreen);
        }

        [TestMethod]
        public void NoDirectoryField_ItIsOnTheGeneralPage()
        {
            m_Settings.ImagesDirectory = @"C:\AresTest\Images";
            ImagesSettingsPage page = new ImagesSettingsPage(m_Settings, Screens, null);
            Assert.IsNull(FindOrNull<TextBox>(page.Page), "images directory still on the images page");

            // set on the general page meanwhile: the images page must not write its old copy back
            m_Settings.ImagesDirectory = @"C:\AresTest\Other";
            page.OnConfirm();

            Assert.AreEqual(@"C:\AresTest\Other", m_Settings.ImagesDirectory);
        }

        private static int IndexOf(ComboBox box, string deviceName)
        {
            for (int i = 0; i < box.Items.Count; ++i)
            {
                if (box.Items[i].ToString().Contains(deviceName))
                    return i;
            }
            Assert.Fail(deviceName + " not offered");
            return -1;
        }

        private static T Find<T>(ImagesSettingsPage page) where T : Control
        {
            T control = FindOrNull<T>(page.Page);
            Assert.IsNotNull(control, typeof(T).Name + " missing");
            return control;
        }

        private static T FindOrNull<T>(Control parent) where T : Control
        {
            foreach (Control child in parent.Controls)
            {
                T found = child as T ?? FindOrNull<T>(child);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
