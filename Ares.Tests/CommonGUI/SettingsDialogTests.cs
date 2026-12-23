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
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using Ares.CommonGUI;
using Ares.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The general page of the settings dialog: the images directory sits
    /// next to the music and sounds directories. OK isn't pressed here: it
    /// commits the settings to shared memory.
    /// </summary>
    [TestClass]
    public class SettingsDialogTests
    {
        private const string ImagesDir = @"C:\AresTest\Images";

        private Ares.Settings.Settings m_Settings;
        private string m_OldDirectory;
        private CultureInfo m_OldUICulture;
        private SettingsDialog m_Dialog;

        [TestInitialize]
        public void SetUp()
        {
            m_Settings = Ares.Settings.Settings.Instance;
            m_OldDirectory = m_Settings.ImagesDirectory;
            m_OldUICulture = Thread.CurrentThread.CurrentUICulture;
            m_Settings.ImagesDirectory = ImagesDir;
        }

        [TestCleanup]
        public void TearDown()
        {
            if (m_Dialog != null)
                m_Dialog.Dispose();
            Thread.CurrentThread.CurrentUICulture = m_OldUICulture;
            m_Settings.ImagesDirectory = m_OldDirectory;
        }

        /// <summary>
        /// In the given language: the German resx overrides positions and sizes.
        /// Shown off-screen: the tab pages get their real size only then.
        /// </summary>
        private void ShowDialog(string culture)
        {
            Thread.CurrentThread.CurrentUICulture = new CultureInfo(culture);
            m_Dialog = new SettingsDialog(m_Settings, new BasicSettings());
            m_Dialog.StartPosition = FormStartPosition.Manual;
            m_Dialog.Location = new Point(-10000, -10000);
            m_Dialog.ShowInTaskbar = false;
            m_Dialog.Show();
        }

        [DataTestMethod]
        [DataRow("en")]
        [DataRow("de")]
        public void ImagesDirectory_ShownBelowTheSoundsDirectory(string culture)
        {
            ShowDialog(culture);
            Control images = Find("imagesDirLabel");
            Control sounds = Find("soundDirLabel");

            Assert.AreEqual(ImagesDir, images.Text);
            Assert.AreSame(sounds.Parent, images.Parent, "not in the directories box");
            Assert.AreEqual(sounds.Left, images.Left);
            Assert.IsTrue(images.Top >= sounds.Bottom, "overlaps the sounds row");
        }

        [DataTestMethod]
        [DataRow("en")]
        [DataRow("de")]
        public void ImagesRow_FitsAndPushesTheOtherBoxesDown(string culture)
        {
            ShowDialog(culture);
            Control images = Find("imagesDirLabel");
            Control directories = images.Parent;

            Assert.IsTrue(images.Bottom <= directories.ClientSize.Height, "row outside the directories box");
            Assert.IsTrue(Find("selectImagesButton").Bottom <= directories.ClientSize.Height, "button outside the directories box");
            foreach (string below in new[] { "groupBox1", "groupBox3" })
            {
                Control box = Find(below);
                Assert.IsFalse(box.Bounds.IntersectsWith(directories.Bounds), below + " overlaps the directories box");
                Assert.IsTrue(box.Bottom <= box.Parent.ClientSize.Height,
                    String.Format("{0} cut off at the bottom of the page: bottom {1}, page height {2}", below, box.Bottom, box.Parent.ClientSize.Height));
            }
        }

        private Control Find(string name)
        {
            Control[] found = m_Dialog.Controls.Find(name, true);
            Assert.AreEqual(1, found.Length, name + " missing");
            return found[0];
        }
    }
}
