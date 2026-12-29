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
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using FileType = Ares.Editor.Actions.FileType;
using TreeNode = Ares.Editor.Actions.TreeNode;

namespace Ares.Editor
{
    /// <summary>
    /// Read-only tree of the images directory with a preview of the selected
    /// image below it. Images and folders are dragged from here into
    /// containers, which creates image elements, or onto an image element.
    /// Refreshed by hand: there is no directory watcher for images.
    /// </summary>
    partial class ImageExplorer : DockContent
    {
        private const int FolderIconIndex = 0;
        private const int ImageIconIndex = 1;
        private const int ErrorIconIndex = 2;

        private static readonly List<IImage> sImageList = new List<IImage>
        {
            ImageResources.Folder,
            ImageResources.ImageFile,
            ImageResources.Error,
        };

        // decode errors show as a black preview, as in the image element editor
        private readonly Ares.CommonGUI.ImageThumbnail m_Preview = new Ares.CommonGUI.ImageThumbnail(errorMessage => { });
        // each new file is decoded at screen size: wait until the selection rests
        // (e.g. arrow key held down) instead of decoding every file passed
        private readonly DispatcherTimer m_PreviewDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };

        private String m_FilledDirectory;

        public ImageExplorer()
        {
            InitializeComponent();
            HideOnClose = true;
            ShowHint = DockState.DockRight;
            Text = String.Format(StringResources.FileExplorerTitle, StringResources.Images);
            treeView1.Images = sImageList;
            previewHost.Child = m_Preview.View;
            m_PreviewDelay.Tick += (sender, e) => ShowPreview();
            treeView1.AfterSelect += (sender, e) => { m_PreviewDelay.Stop(); m_PreviewDelay.Start(); };
            treeView1.ItemDrag += treeView1_ItemDrag;
            refreshButton.Click += (sender, e) => ReFillTree();
            ReFillTree();
        }

        public const String LayoutId = "ImageExplorer";

        public override string PersistString
        {
            get { return LayoutId; }
        }

        /// <summary>At the end of the program (the window is only hidden when its tab is closed).</summary>
        public void DisposePreview()
        {
            m_PreviewDelay.Stop();
            m_Preview.Dispose();
        }

        /// <summary>Fills the tree again if the settings name another directory than the one shown.</summary>
        public void ReFillTreeIfDirectoryChanged()
        {
            if (m_FilledDirectory != Actions.FileTypes.GetDirectory(FileType.Image))
                ReFillTree();
        }

        /// <summary>
        /// The selected image; nothing (black) for a folder or no selection.
        /// </summary>
        private void ShowPreview()
        {
            m_PreviewDelay.Stop();
            DraggedItem item = treeView1.SelectedNode != null ? treeView1.SelectedNode.Tag as DraggedItem : null;
            String relativePath = item != null && item.NodeType == DraggedItemType.File ? item.RelativePath : String.Empty;
            m_Preview.ShowFile(Actions.FileTypes.GetDirectory(FileType.Image), relativePath);
        }

        public void ReFillTree()
        {
            treeView1.Nodes.Clear();
            String directory = Actions.FileTypes.GetDirectory(FileType.Image);
            m_FilledDirectory = directory;
            TreeNode root = CreateNode(StringResources.Images, DraggedItemType.Directory, String.Empty);
            if (System.IO.Directory.Exists(directory))
            {
                FillNode(root, directory, directory);
            }
            treeView1.Nodes.Add(root);
            root.Expand();
            // the selection is gone, or the images directory changed
            ShowPreview();
        }

        private static void FillNode(TreeNode node, String directory, String root)
        {
            try
            {
                String[] subDirs = System.IO.Directory.GetDirectories(directory);
                Array.Sort(subDirs, StringComparer.CurrentCulture);
                foreach (String subDir in subDirs)
                {
                    TreeNode subNode = CreateNode(System.IO.Path.GetFileName(subDir), DraggedItemType.Directory, System.IO.Path.GetRelativePath(root, subDir));
                    FillNode(subNode, subDir, root);
                    node.Nodes.Add(subNode);
                }
                List<String> files = new List<String>(FileSearch.GetFilesInDirectory(FileType.Image, directory, false));
                files.Sort(StringComparer.CurrentCulture);
                foreach (String file in files)
                {
                    node.Nodes.Add(CreateNode(System.IO.Path.GetFileName(file), DraggedItemType.File, System.IO.Path.GetRelativePath(root, file)));
                }
            }
            catch (Exception e)
            {
                // unreadable folder, as in the music and sound explorers
                TreeNode errorNode = new TreeNode(e.Message);
                errorNode.ImageIndex = errorNode.SelectedImageIndex = ErrorIconIndex;
                node.Nodes.Add(errorNode);
            }
        }

        private static TreeNode CreateNode(String text, DraggedItemType nodeType, String relativePath)
        {
            TreeNode node = new TreeNode(text);
            node.ImageIndex = node.SelectedImageIndex = nodeType == DraggedItemType.Directory ? FolderIconIndex : ImageIconIndex;
            node.Tag = new DraggedItem { NodeType = nodeType, ItemType = FileType.Image, RelativePath = relativePath };
            return node;
        }

        private async void treeView1_ItemDrag(object sender, TreeItemDragEventArgs e)
        {
            List<DraggedItem> items = new List<DraggedItem>();
            treeView1.SelectedNodes.ForEach(node =>
            {
                if (node.Tag is DraggedItem item) // error nodes have no tag
                    items.Add(item);
            });
            if (items.Count == 0)
                return;
            FileDragInfo info = new FileDragInfo();
            info.Source = FileSource.LocalFileSystem;
            info.DraggedItems = items;
            DataTransfer transfer = new DataTransfer();
            transfer.Add(DataTransferItem.Create(DragAndDrop.FileDragFormat, info));
            // read-only: files are never moved from here
            await DragDrop.DoDragDropAsync(e.PressedArgs, transfer, DragDropEffects.Copy);
        }
    }
}
