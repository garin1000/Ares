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

namespace Ares.Editor.Actions
{
    /// <summary>
    /// The kinds of files the Editor's File Explorers show.
    /// </summary>
    public enum FileType
    {
        Music, Sound, Image
    }

    /// <summary>
    /// Decisions that depend on the file type, in one place: a new type must
    /// be handled in each of them (unknown types throw).
    /// </summary>
    public static class FileTypes
    {
        public static String GetDirectory(FileType fileType)
        {
            switch (fileType)
            {
                case FileType.Music:
                    return Ares.Settings.Settings.Instance.MusicDirectory;
                case FileType.Sound:
                    return Ares.Settings.Settings.Instance.SoundDirectory;
                case FileType.Image:
                    return Ares.Settings.Settings.Instance.ImagesDirectory;
                default:
                    throw new ArgumentOutOfRangeException("fileType");
            }
        }

        public static SoundFileType ToSoundFileType(FileType fileType)
        {
            switch (fileType)
            {
                case FileType.Music:
                    return SoundFileType.Music;
                case FileType.Sound:
                    return SoundFileType.SoundEffect;
                default:
                    throw new ArgumentOutOfRangeException("fileType");
            }
        }

        /// <summary>
        /// Path of a file found inside the directory, relative to it; the
        /// directory may end with a separator (e.g. a drive root).
        /// </summary>
        public static String GetRelativePath(String directory, String fullPath)
        {
            String prefix = directory.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
            return fullPath.Substring(prefix.Length + 1);
        }

        /// <summary>
        /// Whether files of these types may be dropped into the container.
        /// </summary>
        public static bool MayDrop(System.Collections.Generic.IEnumerable<FileType> fileTypes, Object container)
        {
            foreach (FileType fileType in fileTypes)
            {
                if (fileType == FileType.Image && !Ares.ModelInfo.ImageFiles.ContainerAcceptsImages(container))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Whether a drop onto an image element sets its file: only a single
        /// image file does.
        /// </summary>
        public static bool MaySetImageFile(int draggedCount, FileType firstItemType, bool firstItemIsFile)
        {
            return draggedCount == 1 && firstItemType == FileType.Image && firstItemIsFile;
        }

        /// <summary>
        /// The image element for a dropped image file (path relative to the
        /// images directory), titled like the file.
        /// </summary>
        public static IImageEffect CreateImageElement(String relativePath)
        {
            IImageEffect image = DataModule.ElementFactory.CreateImageEffect(System.IO.Path.GetFileNameWithoutExtension(relativePath));
            image.FilePath = relativePath;
            return image;
        }

        /// <summary>
        /// Patterns of the files listed in a directory of this type.
        /// </summary>
        public static String[] GetFilePatterns(FileType fileType)
        {
            switch (fileType)
            {
                case FileType.Music:
                    return new String[] { "*.wav", "*.mp3", "*.m4a", "*.ogg", "*.opus", "*.pls", "*.m3u", "*.m3u8", "*.flac" };
                case FileType.Sound:
                    return new String[] { "*.wav", "*.mp3", "*.m4a", "*.ogg", "*.opus", "*.flac" };
                case FileType.Image:
                    return Ares.ModelInfo.ImageFiles.FilePatterns;
                default:
                    throw new ArgumentOutOfRangeException("fileType");
            }
        }
    }
}
