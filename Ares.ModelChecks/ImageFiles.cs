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

namespace Ares.ModelInfo
{
    /// <summary>
    /// Which files can be shown as images, and how their paths are stored:
    /// relative to the images directory.
    /// </summary>
    public static class ImageFiles
    {
        private static readonly String[] sExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp" };

        /// <summary>
        /// Pattern for the filter of a file dialog, e.g. "*.jpg;*.png".
        /// </summary>
        public static String FileDialogPattern
        {
            get { return "*" + String.Join(";*", sExtensions); }
        }

        /// <summary>
        /// Whether image files may be dropped into this container: not into
        /// music lists, background sounds or macros.
        /// </summary>
        public static bool ContainerAcceptsImages(Object container)
        {
            // checked first: these are sequential or choice containers, too
            if (container is Ares.Data.IMusicList || container is Ares.Data.IBackgroundSoundChoice)
                return false;
            return container is Ares.Data.ISequentialContainer
                || container is Ares.Data.IElementContainer<Ares.Data.IParallelElement>
                || container is Ares.Data.IElementContainer<Ares.Data.IChoiceElement>;
        }

        /// <summary>
        /// Whether the element (also a container row, a mode element or a
        /// link) may be added to the container: an image only where
        /// <see cref="ContainerAcceptsImages"/> allows it.
        /// </summary>
        public static bool MayAddToContainer(Object container, Ares.Data.IXmlWritable element)
        {
            if (container is Ares.Data.IModeElement containerModeElement)
                container = containerModeElement.StartElement;
            // bounded: links of hand-edited projects may form a cycle
            for (int depth = 0; depth < 32 && element != null; ++depth)
            {
                if (element is Ares.Data.IImageEffect)
                    return ContainerAcceptsImages(container);
                if (element is Ares.Data.IContainerElement row)
                    element = row.InnerElement;
                else if (element is Ares.Data.IModeElement modeElement)
                    element = modeElement.StartElement;
                else if (element is Ares.Data.IReferenceElement reference)
                    element = Ares.Data.DataModule.ElementRepository.GetElement(reference.ReferencedId);
                else
                    return true;
            }
            return true;
        }

        /// <summary>
        /// Patterns of image files, e.g. "*.jpg".
        /// </summary>
        public static String[] FilePatterns
        {
            get { return FileDialogPattern.Split(';'); }
        }

        public static bool IsImageFile(String path)
        {
            String extension = Path.GetExtension(path);
            foreach (String known in sExtensions)
            {
                if (String.Equals(known, extension, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Gets the path of a file relative to the images directory. Fails for
        /// files outside the directory (also via "..") and for invalid paths.
        /// </summary>
        public static bool TryGetRelativePath(String imagesDirectory, String fullPath, out String relativePath)
        {
            relativePath = null;
            String directory;
            String file;
            try
            {
                directory = Path.GetFullPath(imagesDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                file = Path.GetFullPath(fullPath);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (PathTooLongException)
            {
                return false;
            }
            StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!file.StartsWith(directory, comparison) || file.Length == directory.Length)
                return false;
            relativePath = file.Substring(directory.Length);
            return true;
        }
    }
}
