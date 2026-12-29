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
using Ares.Data;
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AresSettings = Ares.Settings.Settings;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// The per-type decisions of the File Explorers in one place: music and
    /// sounds keep their values, images are a third type.
    /// </summary>
    [TestClass]
    public class FileTypesTests
    {
        [TestMethod]
        public void GetDirectory_MusicAndSounds()
        {
            Assert.AreEqual(AresSettings.Instance.MusicDirectory, FileTypes.GetDirectory(FileType.Music));
            Assert.AreEqual(AresSettings.Instance.SoundDirectory, FileTypes.GetDirectory(FileType.Sound));
        }

        [TestMethod]
        public void GetDirectory_Images()
        {
            Assert.AreEqual(AresSettings.Instance.ImagesDirectory, FileTypes.GetDirectory(FileType.Image));
        }

        [TestMethod]
        public void ToSoundFileType_MusicAndSounds()
        {
            Assert.AreEqual(SoundFileType.Music, FileTypes.ToSoundFileType(FileType.Music));
            Assert.AreEqual(SoundFileType.SoundEffect, FileTypes.ToSoundFileType(FileType.Sound));
        }

        [TestMethod]
        public void ToSoundFileType_Image_Throws()
        {
            AssertThrows(() => FileTypes.ToSoundFileType(FileType.Image));
        }

        [TestMethod]
        public void FromSoundFileType_MusicAndSounds()
        {
            Assert.AreEqual(FileType.Music, FileTypes.FromSoundFileType(SoundFileType.Music));
            Assert.AreEqual(FileType.Sound, FileTypes.FromSoundFileType(SoundFileType.SoundEffect));
        }

        [TestMethod]
        public void Values_Stable()
        {
            // the dock layout stores File Explorers as "FileExplorer_<value>"
            Assert.AreEqual(0, (int)FileType.Music);
            Assert.AreEqual(1, (int)FileType.Sound);
            Assert.AreEqual(2, (int)FileType.Image);
        }

        [TestMethod]
        public void GetFilePatterns_MusicAndSounds()
        {
            CollectionAssert.AreEqual(new[] { "*.wav", "*.mp3", "*.m4a", "*.ogg", "*.opus", "*.pls", "*.m3u", "*.m3u8", "*.flac" },
                FileTypes.GetFilePatterns(FileType.Music));
            CollectionAssert.AreEqual(new[] { "*.wav", "*.mp3", "*.m4a", "*.ogg", "*.opus", "*.flac" },
                FileTypes.GetFilePatterns(FileType.Sound));
        }

        [TestMethod]
        public void GetFilePatterns_Images()
        {
            CollectionAssert.AreEqual(new[] { "*.jpg", "*.jpeg", "*.png", "*.bmp", "*.gif", "*.webp" }, FileTypes.GetFilePatterns(FileType.Image));
        }

        [TestMethod]
        public void MaySetImageFile_OneImageFile()
        {
            Assert.IsTrue(FileTypes.MaySetImageFile(1, FileType.Image, true));
        }

        [TestMethod]
        public void MaySetImageFile_NotOtherFilesFoldersOrSeveral()
        {
            Assert.IsFalse(FileTypes.MaySetImageFile(1, FileType.Music, true), "music file");
            Assert.IsFalse(FileTypes.MaySetImageFile(1, FileType.Sound, true), "sound file");
            Assert.IsFalse(FileTypes.MaySetImageFile(1, FileType.Image, false), "folder");
            Assert.IsFalse(FileTypes.MaySetImageFile(2, FileType.Image, true), "several images");
            Assert.IsFalse(FileTypes.MaySetImageFile(0, FileType.Image, true), "nothing");
        }

        [TestMethod]
        public void MayDrop_ImagesOnlyWhereAccepted()
        {
            IElement musicList = DataModule.ElementFactory.CreateSequentialBackgroundMusicList("L");
            IElement scene = DataModule.ElementFactory.CreateParallelContainer("P");

            Assert.IsFalse(FileTypes.MayDrop(new[] { FileType.Music, FileType.Image }, musicList));
            Assert.IsTrue(FileTypes.MayDrop(new[] { FileType.Image }, scene));
        }

        [TestMethod]
        public void MayDrop_SoundFilesAsBefore()
        {
            // the editors accepted all music and sound drops before images existed
            IElement musicList = DataModule.ElementFactory.CreateSequentialBackgroundMusicList("L");
            Assert.IsTrue(FileTypes.MayDrop(new[] { FileType.Music, FileType.Sound }, musicList));
        }

        [TestMethod]
        public void MayDropIntoLibrary_ImagesNotIntoMusicOrSounds()
        {
            Assert.IsFalse(FileTypes.MayDropIntoLibrary(new[] { FileType.Image }, FileType.Music));
            Assert.IsFalse(FileTypes.MayDropIntoLibrary(new[] { FileType.Sound, FileType.Image }, FileType.Sound));
        }

        [TestMethod]
        public void MayDropIntoLibrary_MusicAndSoundsAsBefore()
        {
            // music and sounds could be copied between the two libraries before images existed
            Assert.IsTrue(FileTypes.MayDropIntoLibrary(new[] { FileType.Music, FileType.Sound }, FileType.Music));
            Assert.IsTrue(FileTypes.MayDropIntoLibrary(new[] { FileType.Music }, FileType.Sound));
        }

        [TestMethod]
        public void MayDropFilesIntoLibrary_ImageFilesNotIntoMusicOrSounds()
        {
            // files from the system's file manager
            string[] files = { System.IO.Path.Combine("x", "a.mp3"), System.IO.Path.Combine("x", "map.PNG") };

            Assert.IsFalse(FileTypes.MayDropFilesIntoLibrary(files, FileType.Music));
            Assert.IsFalse(FileTypes.MayDropFilesIntoLibrary(files, FileType.Sound));
        }

        [TestMethod]
        public void MayDropFilesIntoLibrary_OtherFilesAndFoldersAsBefore()
        {
            string[] files = { System.IO.Path.Combine("x", "a.mp3"), System.IO.Path.Combine("x", "folder"), System.IO.Path.Combine("x", "notes.txt") };

            Assert.IsTrue(FileTypes.MayDropFilesIntoLibrary(files, FileType.Music));
        }

        [TestMethod]
        public void CreateImageElement_FromFile()
        {
            string path = System.IO.Path.Combine("maps", "tavern.jpg");

            IImageEffect image = FileTypes.CreateImageElement(path);

            Assert.AreEqual("tavern", image.Title);
            Assert.AreEqual(path, image.FilePath);
            Assert.AreEqual(ImageLayer.Background, image.Layer);
        }

        [TestMethod]
        public void UnknownType_Throws()
        {
            FileType unknown = (FileType)99;
            AssertThrows(() => FileTypes.GetDirectory(unknown));
            AssertThrows(() => FileTypes.ToSoundFileType(unknown));
            AssertThrows(() => FileTypes.GetFilePatterns(unknown));
        }

        private static void AssertThrows(System.Action action)
        {
            try
            {
                action();
            }
            catch (ArgumentOutOfRangeException)
            {
                return;
            }
            Assert.Fail("no ArgumentOutOfRangeException");
        }
    }
}
