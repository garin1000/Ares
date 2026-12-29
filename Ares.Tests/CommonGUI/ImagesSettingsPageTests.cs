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
using Ares.CommonGUI;
using Avalonia.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The images page of the Player's settings dialog: the screen choice.
    /// The images folder is on the General page (SettingsDialogTests).
    /// </summary>
    [TestClass]
    public class ImagesSettingsPageTests
    {
        private const string Primary = "P|0,0,1920x1080";
        private const string Second = "S|1920,0,1280x1024";
        private const string Third = "T|3200,0,800x600";

        private bool m_Called;
        private bool m_Enabled;
        private string m_ScreenId;

        private ImagesSettingsPage CreatePage(bool enabled, string screenId, string excludedId)
        {
            List<ImageScreenOption> screens = new List<ImageScreenOption>
            {
                new ImageScreenOption(Primary, "P", 1920, 1080, true, false, false),
                new ImageScreenOption(Second, "S", 1280, 1024, false, excludedId != Second, screenId == Second && excludedId != Second),
                new ImageScreenOption(Third, "T", 800, 600, false, excludedId != Third, screenId == Third && excludedId != Third),
            };
            return CreatePage(new ImageScreenChoice(enabled, screenId, screens));
        }

        private ImagesSettingsPage CreatePage(ImageScreenChoice choice)
        {
            m_Called = false;
            return new ImagesSettingsPage(choice, (enabled, screenId) =>
            {
                m_Called = true;
                m_Enabled = enabled;
                m_ScreenId = screenId;
            });
        }

        [TestMethod]
        public void ListsOnlySelectableScreens()
        {
            UiTest.Run(() =>
            {
                ImagesSettingsPage page = CreatePage(false, String.Empty, Third);

                ComboBox screens = Find<ComboBox>(page, "screenBox");
                Assert.AreEqual(1, screens.ItemCount, "the primary and the excluded screen must not be offered");
                StringAssert.Contains(screens.Items[0].ToString(), "S");
                StringAssert.Contains(screens.Items[0].ToString(), "1280 x 1024");
                Assert.IsFalse(Find<TextBlock>(page, "noScreenHint").IsVisible, "hint shown although a screen can be chosen");
            });
        }

        [TestMethod]
        public void ChosenScreen_Preselected()
        {
            UiTest.Run(() =>
            {
                ImagesSettingsPage page = CreatePage(true, Third, null);

                Assert.IsTrue(Find<CheckBox>(page, "showCheckBox").IsChecked == true, "enabled state not shown");
                StringAssert.Contains(Find<ComboBox>(page, "screenBox").SelectedItem.ToString(), "T");
            });
        }

        /// <summary>A controller may have changed the choice while the dialog was open: OK on an untouched page keeps that.</summary>
        [TestMethod]
        public void Unchanged_NotPassedOn()
        {
            UiTest.Run(() =>
            {
                ImagesSettingsPage page = CreatePage(true, Third, null);

                page.OnConfirm();

                Assert.IsFalse(m_Called, "unchanged choice passed on");
            });
        }

        [TestMethod]
        public void ChosenScreenNotAttached_KeptOnConfirm()
        {
            UiTest.Run(() =>
            {
                ImagesSettingsPage page = CreatePage(false, "gone|0,0,10x10", null);
                Assert.IsNull(Find<ComboBox>(page, "screenBox").SelectedItem);
                Find<CheckBox>(page, "showCheckBox").IsChecked = true;

                page.OnConfirm();

                Assert.IsTrue(m_Called, "choice not passed on");
                Assert.IsTrue(m_Enabled);
                Assert.AreEqual("gone|0,0,10x10", m_ScreenId, "an unplugged screen must stay chosen");
            });
        }

        [TestMethod]
        public void ChangedChoice_StoredOnConfirm()
        {
            UiTest.Run(() =>
            {
                ImagesSettingsPage page = CreatePage(true, Second, null);
                ComboBox screens = Find<ComboBox>(page, "screenBox");
                screens.SelectedIndex = IndexOf(screens, "T");
                Find<CheckBox>(page, "showCheckBox").IsChecked = false;

                page.OnConfirm();

                Assert.IsTrue(m_Called, "choice not passed on");
                Assert.IsFalse(m_Enabled);
                Assert.AreEqual(Third, m_ScreenId);
            });
        }

        /// <summary>One monitor only: nothing to choose, the page says why.</summary>
        [TestMethod]
        public void NoSelectableScreen_HintShown()
        {
            UiTest.Run(() =>
            {
                List<ImageScreenOption> screens = new List<ImageScreenOption>
                {
                    new ImageScreenOption(Primary, "P", 1920, 1080, true, false, false),
                };
                ImagesSettingsPage page = CreatePage(new ImageScreenChoice(false, String.Empty, screens));

                Assert.AreEqual(0, Find<ComboBox>(page, "screenBox").ItemCount);
                Assert.IsFalse(Find<ComboBox>(page, "screenBox").IsEnabled, "empty screen list enabled");
                Assert.IsTrue(Find<TextBlock>(page, "noScreenHint").IsVisible, "no hint without a second screen");
            });
        }

        [TestMethod]
        public void Title()
        {
            UiTest.Run(() =>
            {
                Assert.IsFalse(String.IsNullOrEmpty(CreatePage(false, String.Empty, null).PageTitle));
            });
        }

        private static int IndexOf(ComboBox box, string name)
        {
            for (int i = 0; i < box.ItemCount; ++i)
            {
                if (box.Items[i].ToString().StartsWith(name + " "))
                    return i;
            }
            Assert.Fail(name + " not offered");
            return -1;
        }

        private static T Find<T>(ImagesSettingsPage page, string name) where T : Control
        {
            T control = ((Control)page.Page).FindControl<T>(name);
            Assert.IsNotNull(control, name + " missing");
            return control;
        }
    }
}
