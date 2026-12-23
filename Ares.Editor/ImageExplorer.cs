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
using System.Drawing;
using System.Windows.Forms;
using FileType = Ares.Editor.Actions.FileType;

namespace Ares.Editor
{
    /// <summary>
    /// Read-only tree of the images directory with a preview of the selected
    /// image below it. Images and folders are dragged from here into
    /// containers, which creates image elements. Built in code (no designer
    /// file); refreshed by hand, as there is no directory watcher for images.
    /// </summary>
    class ImageExplorer : ToolWindow
    {
        private const int FolderIconIndex = 0;
        private const int ImageIconIndex = 1;
        private const int PreviewHeight = 150;

        private readonly TreeView m_Tree = new TreeView();
        private readonly SplitContainer m_Split = new SplitContainer();
        // decode errors show as a black preview, as in the image element editor
        private readonly Ares.CommonGUI.ImageThumbnail m_Preview = new Ares.CommonGUI.ImageThumbnail(errorMessage => { });
        // each new file is decoded at screen size: wait until the selection rests
        // (e.g. arrow key held down) instead of decoding every file passed
        private readonly Timer m_PreviewDelay = new Timer();

        public ImageExplorer()
        {
            Text = String.Format(StringResources.FileExplorerTitle, StringResources.Images);
            Icon = ImageElementIcons.WindowIcon;

            ImageList icons = new ImageList();
            icons.Images.Add(ImageResources.Folder);
            icons.Images.Add(ImageElementIcons.Create());
            m_Tree.ImageList = icons;
            m_Tree.Dock = DockStyle.Fill;
            m_Tree.HideSelection = false;
            m_Tree.ItemDrag += new ItemDragEventHandler(Tree_ItemDrag);
            m_PreviewDelay.Interval = 200;
            m_PreviewDelay.Tick += (sender, e) => ShowPreview();
            m_Tree.AfterSelect += (sender, e) => { m_PreviewDelay.Stop(); m_PreviewDelay.Start(); };

            m_Preview.View.Dock = DockStyle.Fill;
            m_Split.Dock = DockStyle.Fill;
            m_Split.Orientation = Orientation.Horizontal;
            m_Split.FixedPanel = FixedPanel.Panel2;
            m_Split.Panel1.Controls.Add(m_Tree);
            m_Split.Panel2.Controls.Add(m_Preview.View);

            ToolStrip toolStrip = new ToolStrip();
            toolStrip.Dock = DockStyle.Top;
            // the refresh icon of the music and sound explorers; the text becomes its tooltip
            Image refreshImage = (Image)new System.ComponentModel.ComponentResourceManager(typeof(FileExplorer)).GetObject("refreshButton.Image");
            ToolStripButton refreshButton = new ToolStripButton(StringResources.RefreshImages, refreshImage, (sender, e) => ReFillTree());
            refreshButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
            toolStrip.Items.Add(refreshButton);

            Controls.Add(m_Split);
            Controls.Add(toolStrip);
            ReFillTree();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // the split container has its real height only now
            int distance = m_Split.Height - PreviewHeight;
            if (distance > m_Split.Panel1MinSize)
                m_Split.SplitterDistance = distance;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                m_PreviewDelay.Dispose();
                m_Preview.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override string GetPersistString()
        {
            return "ImageExplorer";
        }

        /// <summary>
        /// The selected image; nothing (black) for a folder or no selection.
        /// </summary>
        private void ShowPreview()
        {
            m_PreviewDelay.Stop();
            DraggedItem item = m_Tree.SelectedNode != null ? m_Tree.SelectedNode.Tag as DraggedItem : null;
            String relativePath = item != null && item.NodeType == DraggedItemType.File ? item.RelativePath : String.Empty;
            m_Preview.ShowFile(Actions.FileTypes.GetDirectory(FileType.Image), relativePath);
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
            // the selection is gone, or the images directory changed
            ShowPreview();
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
