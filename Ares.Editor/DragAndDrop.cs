/*
 Copyright (c) 2015 [Joerg Ruedenauer]
 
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
using System.Linq;
using Avalonia.Input;
using Avalonia.Platform.Storage;

using Ares.Data;
using Ares.Editor.Actions;

namespace Ares.Editor
{
    class DragAndDrop
    {
        /// <summary>Drag &amp; drop format for files and folders dragged from the file explorers.</summary>
        public static readonly Avalonia.Input.DataFormat<FileDragInfo> FileDragFormat = Avalonia.Input.DataFormat.CreateInProcessFormat<FileDragInfo>("Ares.FileDragInfo");

        /// <summary>
        /// The files and folders of a drag: dragged from a File Explorer (in-process format) or from the
        /// system's file manager. System files become dragged items of the library they are in; files
        /// outside the music and sounds libraries (or of unsupported types) go into <paramref name="unusableFiles"/>.
        /// Returns null if the drag holds neither, or no usable file.
        /// </summary>
        public static FileDragInfo GetFileDragInfo(Avalonia.Input.IDataTransfer data, List<String> unusableFiles)
        {
            FileDragInfo info = data.TryGetValue(FileDragFormat);
            if (info != null)
                return info;
            Avalonia.Platform.Storage.IStorageItem[] droppedFiles = data.TryGetFiles();
            if (droppedFiles == null || droppedFiles.Length == 0)
                return null;
            List<String> paths = new List<String>();
            foreach (var item in droppedFiles)
            {
                String path = Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(item);
                if (!String.IsNullOrEmpty(path))
                    paths.Add(path);
            }
            List<DraggedItem> items = GetDraggedItemsForLocalPaths(paths, Settings.Settings.Instance.MusicDirectory, Settings.Settings.Instance.SoundDirectory,
                Settings.Settings.Instance.ImagesDirectory, unusableFiles);
            if (items.Count == 0)
                return null;
            return new FileDragInfo { Source = FileSource.LocalFileSystem, DraggedItems = items };
        }

        /// <summary>
        /// Dragged items for local files and folders inside the music, sounds or images library. If one library
        /// contains another, a path belongs to the inner one.
        /// </summary>
        public static List<DraggedItem> GetDraggedItemsForLocalPaths(IEnumerable<String> paths, String musicDirectory, String soundDirectory, String imagesDirectory,
            List<String> unusableFiles)
        {
            List<DraggedItem> items = new List<DraggedItem>();
            foreach (String rawPath in paths)
            {
                String path = System.IO.Path.GetFullPath(rawPath);
                FileType type = FileType.Music;
                String relative = null;
                // as before: music only if it is strictly inside the sounds library
                ChooseInnerLibrary(path, soundDirectory, FileType.Sound, ref type, ref relative);
                ChooseInnerLibrary(path, musicDirectory, FileType.Music, ref type, ref relative);
                ChooseInnerLibrary(path, imagesDirectory, FileType.Image, ref type, ref relative);
                if (relative == null)
                {
                    unusableFiles?.Add(path);
                    continue;
                }
                if (System.IO.Directory.Exists(path))
                {
                    items.Add(new DraggedItem { NodeType = DraggedItemType.Directory, ItemType = type, RelativePath = relative });
                }
                else if (System.IO.File.Exists(path) && FileSearch.HasSupportedExtension(type, path))
                {
                    items.Add(new DraggedItem { NodeType = DraggedItemType.File, ItemType = type, RelativePath = relative });
                }
                else
                {
                    unusableFiles?.Add(path);
                }
            }
            return items;
        }

        /// <summary>The library of the shortest relative path so far (the innermost library).</summary>
        private static void ChooseInnerLibrary(String path, String libraryDirectory, FileType libraryType, ref FileType type, ref String relative)
        {
            if (String.IsNullOrEmpty(libraryDirectory))
                return;
            String libraryRelative = Ares.TagsImport.FileOperations.GetRelativePath(path, System.IO.Path.GetFullPath(libraryDirectory));
            if (libraryRelative != null && (relative == null || libraryRelative.Length < relative.Length))
            {
                type = libraryType;
                relative = libraryRelative;
            }
        }

        public static IEnumerable<IElement> GetElementsFromDroppedItems(FileDragInfo dragInfo)
        {
            return DoGetElementsFromDroppedItems(dragInfo, Settings.Settings.Instance.MusicDirectory, Settings.Settings.Instance.SoundDirectory,
                Settings.Settings.Instance.ImagesDirectory, System.Threading.CancellationToken.None, null);
        }

        public static System.Threading.Tasks.Task<IList<IElement>> GetElementsFromDroppedItemsAsync(FileDragInfo dragInfo, System.Threading.CancellationToken token, Ares.ModelInfo.IProgressMonitor progressMonitor)
        {
            String musicDirectory = Settings.Settings.Instance.MusicDirectory;
            String soundDirectory = Settings.Settings.Instance.SoundDirectory;
            String imagesDirectory = Settings.Settings.Instance.ImagesDirectory;
            return System.Threading.Tasks.Task.Factory.StartNew(() =>
                {
                    try
                    {
                        var result = new List<IElement>(DoGetElementsFromDroppedItems(dragInfo, musicDirectory, soundDirectory, imagesDirectory, token, progressMonitor));
                        return (IList<IElement>)result;
                    }
                    catch (OperationCanceledException)
                    {
                        return null;
                    }
                    catch (AggregateException)
                    {
                        return null;
                    }
                });
        }

        private static IEnumerable<IElement> DoGetElementsFromDroppedItems(FileDragInfo dragInfo, String musicDirectory, String soundDirectory, String imagesDirectory,
            System.Threading.CancellationToken token, Ares.ModelInfo.IProgressMonitor progressMonitor)
        {
            Ares.TagsImport.SequentialProgressMonitor monitor1 = null, monitor2 = null;
            if (progressMonitor != null)
            {
                monitor1 = new TagsImport.SequentialProgressMonitor(progressMonitor, 0.1, 9.9);
            }

            HashSet<String> allowedItems = null;
            HashSet<String> unallowedItems = null;
            if (dragInfo.TagsFilter != null && dragInfo.TagsFilter.FilterMode != TagsFilterMode.NoFilter)
            {
                IList<String> files = null;
                try
                {
                    var dbRead = Ares.Tags.TagsModule.GetTagsDB().ReadInterface;
                    if (dragInfo.TagsFilter.FilterMode == TagsFilterMode.NormalFilter)
                    {
                        switch (dragInfo.TagsFilter.TagCategoryCombination)
                        {
                            case TagCategoryCombination.UseOneTagOfEachCategory:
                                files = dbRead.GetAllFilesWithAnyTagInEachCategory(dragInfo.TagsFilter.TagsByCategories);
                                break;
                            case TagCategoryCombination.UseAnyTag:
                                {
                                    HashSet<int> allTags = new HashSet<int>();
                                    foreach (var entry in dragInfo.TagsFilter.TagsByCategories)
                                    {
                                        allTags.UnionWith(entry.Value);
                                    }
                                    files = dbRead.GetAllFilesWithAnyTag(allTags);
                                }
                                break;
                            case TagCategoryCombination.UseAllTags:
                            default:
                                {
                                    HashSet<int> allTags = new HashSet<int>();
                                    foreach (var entry in dragInfo.TagsFilter.TagsByCategories)
                                    {
                                        allTags.UnionWith(entry.Value);
                                    }
                                    files = dbRead.GetAllFilesWithAllTags(allTags);
                                }
                                break;
                        }
                        if (files != null)
                        {
                            allowedItems = new HashSet<string>();
                            allowedItems.UnionWith(files);
                        }
                    }
                    else
                    {
                        files = dbRead.GetAllFilesWithAnyTag();
                        if (files != null)
                        {
                            unallowedItems = new HashSet<string>();
                            unallowedItems.UnionWith(files);
                        }
                    }
                }
                catch (Ares.Tags.TagsDbException)
                {
                    files = null;
                }
            }

            Dictionary<string, DraggedItem> uniqueItems = new Dictionary<string, DraggedItem>();
            foreach (DraggedItem item in dragInfo.DraggedItems)
            {
                AddItemsToSet(uniqueItems, item, allowedItems, unallowedItems, musicDirectory, soundDirectory, imagesDirectory, token);
                token.ThrowIfCancellationRequested();
                if (monitor1 != null)
                    monitor1.IncreaseProgress(100.0 / dragInfo.DraggedItems.Count);
            }

            if (progressMonitor != null)
                monitor2 = new TagsImport.SequentialProgressMonitor(progressMonitor, 10.0, 90.0);
            foreach (DraggedItem item in uniqueItems.Values)
            {
                yield return CreateFileElement(item, musicDirectory, soundDirectory);
                token.ThrowIfCancellationRequested();
                if (monitor2 != null)
                    monitor2.IncreaseProgress(100.0 / uniqueItems.Count);
            }
        }

        private static String GetBaseDirectory(FileType fileType, String musicDirectory, String soundDirectory, String imagesDirectory)
        {
            switch (fileType)
            {
                case FileType.Music:
                    return musicDirectory;
                case FileType.Sound:
                    return soundDirectory;
                case FileType.Image:
                    return imagesDirectory;
                default:
                    throw new ArgumentOutOfRangeException("fileType");
            }
        }

        private static IElement CreateFileElement(DraggedItem item, String musicDirectory, String soundDirectory)
        {
            if (item.ItemType == FileType.Image)
                return FileTypes.CreateImageElement(item.RelativePath);
            IFileElement element = Ares.Data.DataModule.ElementFactory.CreateFileElement(item.RelativePath, FileTypes.ToSoundFileType(item.ItemType));
            String dir = item.ItemType == FileType.Music ? musicDirectory : soundDirectory;
            String path = System.IO.Path.Combine(dir, item.RelativePath);
            Ares.ModelInfo.AudioFileTags tag = Ares.ModelInfo.AudioFileTags.Read(path, true, true);
            if (!String.IsNullOrEmpty(tag != null ? tag.Title : String.Empty))
            {
                element.Title = tag.Title;
            }
            else if (String.IsNullOrEmpty(item.Title))
            {
                element.Title = System.IO.Path.GetFileNameWithoutExtension(path);
            }
            else
            {
                element.Title = item.Title;
            }
            return element;
        }

        private static void AddItemsToSet(Dictionary<String, DraggedItem> uniqueItems, DraggedItem item, HashSet<String> allowedItems, HashSet<String> unallowedItems,
            String musicDirectory, String soundDirectory, String imagesDirectory, System.Threading.CancellationToken token)
        {
            String baseDir = GetBaseDirectory(item.ItemType, musicDirectory, soundDirectory, imagesDirectory);
            String path = System.IO.Path.Combine(baseDir, item.RelativePath);
            if (item.NodeType == DraggedItemType.Directory)
            {
                if (System.IO.Directory.Exists(path))
                {
                    foreach (String file in FileSearch.GetFilesInDirectory(item.ItemType, path, true))
                    {
                        AddItemsToSet(uniqueItems, new DraggedItem { NodeType = DraggedItemType.File, ItemType = item.ItemType, RelativePath = Ares.TagsImport.FileOperations.GetRelativePath(file, baseDir) ?? System.IO.Path.GetFileName(file) }, 
                            allowedItems, unallowedItems, musicDirectory, soundDirectory, imagesDirectory, token);
                        token.ThrowIfCancellationRequested();
                    }
                }
            }
            else
            {
                if (allowedItems == null || allowedItems.Contains(item.RelativePath, StringComparer.InvariantCultureIgnoreCase))
                {
                    if (unallowedItems == null || !unallowedItems.Contains(item.RelativePath, StringComparer.InvariantCultureIgnoreCase))
                    {
                        String key = System.IO.Path.GetFullPath(path);
                        if (!uniqueItems.ContainsKey(path))
                        {
                            uniqueItems[key] = item;
                        }
                    }
                }
            }
        }

    }
}
