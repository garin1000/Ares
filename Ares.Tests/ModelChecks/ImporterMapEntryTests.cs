/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer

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
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// Where a package (.apkg) entry is extracted to. Packages are shared, so
    /// entry names are untrusted (S5); the project file sits at the root (S1).
    /// </summary>
    [TestClass]
    public class ImporterMapEntryTests
    {
        private const string MusicDir = @"C:\Library\Music";
        private const string SoundDir = @"C:\Library\Sounds";

        [TestMethod]
        public void MusicEntry_InMusicDirectory() // (G)
        {
            Assert.AreEqual(Path.Combine(MusicDir, @"Folder\a.mp3"), Importer.MapEntry("Music/Folder/a.mp3", MusicDir, SoundDir));
        }

        [TestMethod]
        public void SoundEntry_InSoundDirectory() // (G)
        {
            Assert.AreEqual(Path.Combine(SoundDir, @"Door\open.wav"), Importer.MapEntry("Sounds/Door/open.wav", MusicDir, SoundDir));
        }

        [TestMethod]
        public void DotsInsideFileName_Allowed() // (G)
        {
            Assert.AreEqual(Path.Combine(MusicDir, "a..b.mp3"), Importer.MapEntry("Music/a..b.mp3", MusicDir, SoundDir));
        }

        [TestMethod]
        public void ProjectFileNameStartingWithMusicOrSounds_IsProjectEntry()
        {
            Assert.AreEqual(String.Empty, Importer.MapEntry("Music night.ares", MusicDir, SoundDir));
            Assert.AreEqual(String.Empty, Importer.MapEntry("Soundscape.ares", MusicDir, SoundDir));
        }

        [TestMethod]
        public void ParentDirectorySegment_Rejected()
        {
            Assert.IsNull(Importer.MapEntry("Music/../../Users/x/Startup/a.exe", MusicDir, SoundDir));
            Assert.IsNull(Importer.MapEntry("Sounds/Door/../../../a.exe", MusicDir, SoundDir));
            Assert.IsNull(Importer.MapEntry(@"Music/Folder\..\..\a.exe", MusicDir, SoundDir));
            Assert.IsNull(Importer.MapEntry("Music/..", MusicDir, SoundDir));
        }

        [TestMethod]
        public void EntryResolvingToTheDirectoryItself_Rejected()
        {
            Assert.IsNull(Importer.MapEntry("Music/a/..", MusicDir, SoundDir));
            Assert.IsNull(Importer.MapEntry("Sounds/", MusicDir, SoundDir));
        }

        [TestMethod]
        public void ParentSegmentInsideLibrary_Resolved()
        {
            // the exporter writes playlist entries like this for "..\Rock\a.mp3" lines
            Assert.AreEqual(Path.Combine(MusicDir, @"Rock\a.mp3"), Importer.MapEntry("Music/Lists/../Rock/a.mp3", MusicDir, SoundDir));
            Assert.AreEqual(Path.Combine(MusicDir, "a.mp3"), Importer.MapEntry("Music/./a.mp3", MusicDir, SoundDir));
        }

        [TestMethod]
        public void SegmentOfDotsAndSpaces_Rejected()
        {
            // Windows trims trailing dots and spaces, so these may act as ".."
            Assert.IsNull(Importer.MapEntry("Music/.../a.exe", MusicDir, SoundDir));
            Assert.IsNull(Importer.MapEntry("Music/.. /a.exe", MusicDir, SoundDir));
        }

        [TestMethod]
        public void RootedEntry_Rejected()
        {
            Assert.IsNull(Importer.MapEntry(@"Music/C:\Windows\a.exe", MusicDir, SoundDir));
            Assert.IsNull(Importer.MapEntry("Music//server/share/a.exe", MusicDir, SoundDir));
            Assert.IsNull(Importer.MapEntry(@"Sounds/\a.exe", MusicDir, SoundDir));
        }
    }
}
