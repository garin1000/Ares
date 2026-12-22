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
using System.Windows.Forms;
using FileType = Ares.Editor.Actions.FileType;

namespace Ares.Editor
{
    /// <summary>
    /// Read-only tree of the images directory. Images and folders are dragged
    /// from here into containers, which creates image elements. Built in
    /// code (no designer file); refreshed by hand, as there is no directory
    /// watcher for images.
    /// </summary>
    class ImageExplorer : ToolWindow
    {
        private const int FolderIconIndex = 0;
        private const int ImageIconIndex = 1;

        private readonly TreeView m_Tree = new TreeView();

        public ImageExplorer()
        {
            Text = String.Format(StringResources.FileExplorerTitle, StringResources.Images);

            ImageList icons = new ImageList();
            icons.Images.Add(ImageResources.Folder);
            icons.Images.Add(ImageElementIcons.Create());
            m_Tree.ImageList = icons;
            m_Tree.Dock = DockStyle.Fill;
            m_Tree.HideSelection = false;
            m_Tree.ItemDrag += new ItemDragEventHandler(Tree_ItemDrag);

            ToolStrip toolStrip = new ToolStrip();
            toolStrip.Dock = DockStyle.Top;
            toolStrip.Items.Add(new ToolStripButton(StringResources.RefreshImages, null, (sender, e) => ReFillTree()));

            Controls.Add(m_Tree);
            Controls.Add(toolStrip);
            ReFillTree();
        }

        protected override string GetPersistString()
        {
            return "ImageExplorer";
        }

        public void ReFillTree()
        {
            m_Tree.BeginUpdate();
            try
            {
                m_Tree.Nodes.Clear();
                String directory = Actions.FileTypes.GetDirectory(FileType.Image);
                TreeNode root = CreateNode(StringResources.Images, DraggedItemType.Directory, String.Empty);
                if (System.IO.Directory.Exists(directory))
                {
                    FillNode(root, directory, directory);
                }
                m_Tree.Nodes.Add(root);
                root.Expand();
            }
            finally
            {
                m_Tree.EndUpdate();
            }
        }

        private void FillNode(TreeNode node, String directory, String root)
        {
            try
            {
                String[] subDirs = System.IO.Directory.GetDirectories(directory);
                Array.Sort(subDirs, StringComparer.CurrentCulture);
                foreach (String subDir in subDirs)
                {
                    TreeNode subNode = CreateNode(System.IO.Path.GetFileName(subDir), DraggedItemType.Directory, Actions.FileTypes.GetRelativePath(root, subDir));
                    FillNode(subNode, subDir, root);
                    node.Nodes.Add(subNode);
                }
                List<String> files = new List<String>(FileSearch.GetFilesInDirectory(FileType.Image, directory, false));
                files.Sort(StringComparer.CurrentCulture);
                foreach (String file in files)
                {
                    node.Nodes.Add(CreateNode(System.IO.Path.GetFileName(file), DraggedItemType.File, Actions.FileTypes.GetRelativePath(root, file)));
                }
            }
            catch (System.IO.IOException)
            {
                // unreadable folder: shown empty
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static TreeNode CreateNode(String text, DraggedItemType nodeType, String relativePath)
        {
            TreeNode node = new TreeNode(text);
            node.ImageIndex = node.SelectedImageIndex = nodeType == DraggedItemType.Directory ? FolderIconIndex : ImageIconIndex;
            node.Tag = new DraggedItem { NodeType = nodeType, ItemType = FileType.Image, RelativePath = relativePath };
            return node;
        }

        private void Tree_ItemDrag(object sender, ItemDragEventArgs e)
        {
            TreeNode node = e.Item as TreeNode;
            if (node == null)
                return;
            FileDragInfo info = new FileDragInfo();
            info.Source = FileSource.LocalFileSystem;
            info.DraggedItems = new List<DraggedItem> { (DraggedItem)node.Tag };
            DoDragDrop(info, DragDropEffects.Copy);
        }
    }
}
