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

namespace Ares.Data
{
    /// <summary>
    /// Image paths in projects (image elements, idle image) are relative to
    /// the images directory and must stay inside it.
    /// </summary>
    public static class ImagePaths
    {
        // .NET (unlike .NET Framework) no longer refuses these in paths; ':' would open alternate data streams
        private static readonly char[] InvalidOnWindows = { ':', '*', '?', '"', '<', '>', '|' };

        /// <summary>
        /// The full path of an image. Fails for empty, rooted (drive, "\", UNC)
        /// and invalid paths, for paths leaving the directory via "..", and
        /// without an images directory. Backslashes (projects made on Windows)
        /// are separators everywhere.
        /// </summary>
        public static bool TryResolve(String imagesDirectory, String relativePath, out String fullPath)
        {
            fullPath = null;
            if (String.IsNullOrEmpty(imagesDirectory) || String.IsNullOrEmpty(relativePath))
                return false;
            relativePath = relativePath.Replace('\\', '/');
            if (relativePath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                return false;
            if (OperatingSystem.IsWindows() && relativePath.IndexOfAny(InvalidOnWindows) >= 0)
                return false;
            try
            {
                if (Path.IsPathRooted(relativePath))
                    return false;
                String directory = Path.GetFullPath(imagesDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                String file = Path.GetFullPath(Path.Combine(directory, relativePath));
                StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                // the directory itself ("./", "maps/../") is no image
                if (!file.StartsWith(directory, comparison) || file.Length == directory.Length)
                    return false;
                fullPath = file;
                return true;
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
        }
    }
}
