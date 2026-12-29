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
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AresSettings = Ares.Settings.Settings;

namespace Ares.Tests.Settings
{
    /// <summary>
    /// Settings is a process-wide singleton: each test saves the current values
    /// to a temp directory first and reads them back afterwards. Only temp
    /// directories are used, never the real settings file.
    /// </summary>
    [TestClass]
    public class ImageSettingsTests
    {
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";

        private string m_TempDir;
        private string m_BackupDir;
        private string m_TestDir;

        [TestInitialize]
        public void SaveCurrentSettings()
        {
            m_TempDir = Path.Combine(Path.GetTempPath(), "AresImageSettingsTests_" + Guid.NewGuid().ToString("N"));
            m_BackupDir = Path.Combine(m_TempDir, "backup");
            m_TestDir = Path.Combine(m_TempDir, "test");
            Directory.CreateDirectory(m_TestDir);
            AresSettings.Instance.WriteToFile(m_BackupDir);
        }

        [TestCleanup]
        public void RestoreSettings()
        {
            AresSettings.Instance.ReadFromFile(m_BackupDir);
            Directory.Delete(m_TempDir, true);
        }

        [TestMethod]
        public void WriteRead_RoundTripsImageSettings()
        {
            AresSettings settings = AresSettings.Instance;
            settings.ImagesDirectory = Path.Combine(Root, "AresTest", "Images");
            settings.ImageDisplayEnabled = true;
            settings.ImageDisplayScreen = @"\\.\DISPLAY2";
            settings.WriteToFile(m_TestDir);
            settings.ImagesDirectory = Path.Combine(Root, "Other");
            settings.ImageDisplayEnabled = false;
            settings.ImageDisplayScreen = @"\\.\DISPLAY9";

            Assert.IsTrue(settings.ReadFromFile(m_TestDir));

            Assert.AreEqual(Path.Combine(Root, "AresTest", "Images"), settings.ImagesDirectory);
            Assert.IsTrue(settings.ImageDisplayEnabled);
            Assert.AreEqual(@"\\.\DISPLAY2", settings.ImageDisplayScreen);
        }

        [TestMethod]
        public void Read_OldFileWithoutImages_UsesDefaults()
        {
            AresSettings settings = AresSettings.Instance;
            settings.ImagesDirectory = Path.Combine(Root, "Other");
            settings.ImageDisplayEnabled = true;
            settings.ImageDisplayScreen = @"\\.\DISPLAY9";
            WriteSettingsFile("  <MusicDirectory>" + Path.Combine(Root, "Music") + "</MusicDirectory>\r\n");

            Assert.IsTrue(settings.ReadFromFile(m_TestDir));

            Assert.AreEqual(ExpectedDefaultImagesDirectory, settings.ImagesDirectory);
            Assert.IsFalse(settings.ImageDisplayEnabled);
            Assert.AreEqual(String.Empty, settings.ImageDisplayScreen);
        }

        [TestMethod]
        public void Defaults_ImagesDirectoryWrittenToTheFile()
        {
            // as the music and sounds folders: the default is stored
            Assert.IsFalse(AresSettings.Instance.ReadFromFile(Path.Combine(m_TempDir, "missing")));

            AresSettings.Instance.WriteToFile(m_TestDir);

            Assert.AreEqual(ExpectedDefaultImagesDirectory, SavedImagesDirectory());
        }

        [TestMethod]
        public void Read_EmptyImagesDirectory_DefaultWrittenToTheFile()
        {
            WriteSettingsFile("  <Images Directory=\"\"/>\r\n");
            Assert.IsTrue(AresSettings.Instance.ReadFromFile(m_TestDir));

            AresSettings.Instance.WriteToFile(m_TestDir);

            Assert.AreEqual(ExpectedDefaultImagesDirectory, AresSettings.Instance.ImagesDirectory);
            Assert.AreEqual(ExpectedDefaultImagesDirectory, SavedImagesDirectory());
        }

        [TestMethod]
        public void NullScreen_ReadsAsEmpty()
        {
            AresSettings.Instance.ImageDisplayScreen = null;

            Assert.AreEqual(String.Empty, AresSettings.Instance.ImageDisplayScreen);
        }

        [TestMethod]
        public void Read_ImagesWithContentBeforeOtherElement_BothRead()
        {
            string images = Path.Combine(Root, "Img");
            string music = Path.Combine(Root, "AfterImages");
            WriteSettingsFile(
                "  <Images Directory=\"" + images + "\" DisplayEnabled=\"true\" Screen=\"S2\"><Future/></Images>\r\n" +
                "  <MusicDirectory>" + music + "</MusicDirectory>\r\n");

            Assert.IsTrue(AresSettings.Instance.ReadFromFile(m_TestDir));

            Assert.AreEqual(images, AresSettings.Instance.ImagesDirectory);
            Assert.AreEqual("S2", AresSettings.Instance.ImageDisplayScreen);
            Assert.AreEqual(music, AresSettings.Instance.MusicDirectory);
        }

        [TestMethod]
        public void Read_ImagesWithoutAttributes_UsesDefaults()
        {
            AresSettings.Instance.ImageDisplayEnabled = true;
            WriteSettingsFile("  <Images/>\r\n");

            Assert.IsTrue(AresSettings.Instance.ReadFromFile(m_TestDir));

            Assert.AreEqual(ExpectedDefaultImagesDirectory, AresSettings.Instance.ImagesDirectory);
            Assert.IsFalse(AresSettings.Instance.ImageDisplayEnabled);
            Assert.AreEqual(String.Empty, AresSettings.Instance.ImageDisplayScreen);
        }

        [TestMethod]
        public void RelativeImagesDirectory_ResolvedAgainstSettingsFolder_AndStaysRelativeWhenSaved()
        {
            WriteSettingsFile("  <Images Directory=\"../Pictures\"/>\r\n");

            Assert.IsTrue(AresSettings.Instance.ReadFromFile(m_TestDir));

            Assert.AreEqual(Path.Combine(m_TempDir, "Pictures"), AresSettings.Instance.ImagesDirectory);
            AresSettings.Instance.WriteToFile(m_TestDir);
            XElement saved = XElement.Load(Path.Combine(m_TestDir, AresSettings.Instance.settingsFileName));
            Assert.AreEqual("../Pictures", (string)saved.Element("Images").Attribute("Directory"));
        }

        [TestMethod]
        public void SyncWithOtherImagesDirectory_FundamentalChange()
        {
            // as for the music and sounds folders: the players take the new folder
            Ares.Settings.SettingsData other = SameAsCurrent();
            other.ImagesDirectory = Path.Combine(Root, "OtherImages");

            Assert.IsTrue(AresSettings.Instance.CompareForFundamentalChange(other));
        }

        [TestMethod]
        public void SyncWithSameImagesDirectory_NoFundamentalChange()
        {
            Assert.IsFalse(AresSettings.Instance.CompareForFundamentalChange(SameAsCurrent()));
        }

        private static Ares.Settings.SettingsData SameAsCurrent()
        {
            AresSettings settings = AresSettings.Instance;
            Ares.Settings.SettingsData data = new Ares.Settings.SettingsData();
            data.MusicDirectory = settings.MusicDirectory;
            data.SoundDirectory = settings.SoundDirectory;
            data.ImagesDirectory = settings.ImagesDirectory;
            data.WebTcpPort = settings.WebTcpPort;
            data.UseWebNetwork = settings.UseWebNetwork;
            data.UdpPort = settings.UdpPort;
            data.OutputDeviceIndex = settings.OutputDeviceIndex;
            return data;
        }

        /// <summary>A folder of its own, apart from the user's personal pictures.</summary>
        private static string ExpectedDefaultImagesDirectory
        {
            get
            {
                string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (String.IsNullOrEmpty(pictures))
                    pictures = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Pictures");
                return Path.Combine(pictures, "Ares");
            }
        }

        private string SavedImagesDirectory()
        {
            XElement saved = XElement.Load(Path.Combine(m_TestDir, AresSettings.Instance.settingsFileName));
            return (string)saved.Element("Images").Attribute("Directory");
        }

        private void WriteSettingsFile(string innerXml)
        {
            File.WriteAllText(Path.Combine(m_TestDir, AresSettings.Instance.settingsFileName),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n<Settings Version=\"1\">\r\n" + innerXml + "</Settings>");
        }
    }
}
