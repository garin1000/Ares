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
    /// The kinds of files the Editor's File Explorers show. The values are
    /// stored in the dock layout ("FileExplorer_&lt;value&gt;").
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

        /// <summary>Only for music and sounds.</summary>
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

        public static FileType FromSoundFileType(SoundFileType soundFileType)
        {
            return soundFileType == SoundFileType.Music ? FileType.Music : FileType.Sound;
        }

        /// <summary>
        /// Whether files of these types may be dropped into the container:
        /// images not into music lists, background sounds or macros.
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
        /// Whether dragged files of these types may be dropped into the File
        /// Explorer of a library.
        /// </summary>
        public static bool MayDropIntoLibrary(System.Collections.Generic.IEnumerable<FileType> fileTypes, FileType library)
        {
            foreach (FileType fileType in fileTypes)
            {
                if ((fileType == FileType.Image) != (library == FileType.Image))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Whether files from the system's file manager may be dropped into the
        /// File Explorer of a library: no image files into music or sounds.
        /// </summary>
        public static bool MayDropFilesIntoLibrary(System.Collections.Generic.IEnumerable<String> paths, FileType library)
        {
            if (library == FileType.Image)
                return true;
            foreach (String path in paths)
            {
                if (Ares.ModelInfo.ImageFiles.IsImageFile(path))
                    return false;
            }
            return true;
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
        /// Whether dragged items may set the file of an image element: exactly
        /// one image file.
        /// </summary>
        public static bool MaySetImageFile(int draggedCount, FileType firstItemType, bool firstItemIsFile)
        {
            return draggedCount == 1 && firstItemType == FileType.Image && firstItemIsFile;
        }

        /// <summary>Patterns of the files listed in a directory of this type.</summary>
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
