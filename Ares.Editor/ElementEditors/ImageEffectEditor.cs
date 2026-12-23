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
using System.Windows.Forms;
using Ares.Data;
using Ares.ModelInfo;

namespace Ares.Editor.ElementEditors
{
    /// <summary>
    /// Editor for an image element. The layout is built in code (no designer
    /// file). Every change is its own undo step.
    /// </summary>
    class ImageEffectEditor : EditorBase
    {
        private IImageEffect m_Element;
        private IModeElement m_ModeElement;
        private IProject m_Project;
        private bool listen = true;

        private readonly TextBox nameBox = new TextBox();
        private readonly TextBox fileBox = new TextBox();
        private readonly ComboBox layerBox = new ComboBox();
        private readonly ComboBox fitModeBox = new ComboBox();
        private readonly NumericUpDown maximumSizeBox = new NumericUpDown();
        private readonly CheckBox hidesOverlaysBox = new CheckBox();
        // errors aren't shown: missing files are listed in the error window, and an
        // unreadable file is reported when it is played
        private readonly Ares.CommonGUI.ImageThumbnail m_Thumbnail = new Ares.CommonGUI.ImageThumbnail(errorMessage => { });

        public ImageEffectEditor()
        {
            BuildLayout();
        }

        public void SetElement(IImageEffect element, IProject project, IModeElement modeElement)
        {
            ElementId = element.Id;
            m_Element = element;
            m_ModeElement = modeElement;
            m_Project = project;
            Update(m_Element.Id, Actions.ElementChanges.ChangeType.Renamed);
            Update(m_Element.Id, Actions.ElementChanges.ChangeType.Changed);
            Actions.ElementChanges.Instance.AddListener(ElementId, Update);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && m_Element != null)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
            }
            if (disposing)
            {
                m_Thumbnail.Dispose();
            }
            base.Dispose(disposing);
        }

        private void BuildLayout()
        {
            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.Padding = new Padding(6);
            table.ColumnCount = 3;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            nameBox.Dock = DockStyle.Fill;
            nameBox.TextChanged += nameBox_TextChanged;
            AddRow(table, StringResources.ImageName, nameBox, null);

            // the file is set by dragging it from the Image File Explorer onto the editor
            fileBox.Dock = DockStyle.Fill;
            fileBox.ReadOnly = true;
            // as before; set explicitly, else a read-only box ignores the grey hint colour
            fileBox.BackColor = System.Drawing.SystemColors.Control;
            AddRow(table, StringResources.ImageFile, fileBox, null);

            layerBox.DropDownStyle = ComboBoxStyle.DropDownList;
            layerBox.Items.Add(StringResources.ImageLayerBackground);
            layerBox.Items.Add(StringResources.ImageLayerOverlay);
            layerBox.Width = 250;
            layerBox.SelectedIndexChanged += (sender, e) => ApplyChange();
            AddRow(table, StringResources.ImageLayer, layerBox, null);

            fitModeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            fitModeBox.Items.Add(StringResources.ImageFitModeFit);
            fitModeBox.Items.Add(StringResources.ImageFitModeFill);
            fitModeBox.Items.Add(StringResources.ImageFitModeStretch);
            fitModeBox.Width = 250;
            fitModeBox.SelectedIndexChanged += (sender, e) => ApplyChange();
            AddRow(table, StringResources.ImageFitMode, fitModeBox, null);

            maximumSizeBox.Minimum = 1;
            maximumSizeBox.Maximum = 100;
            maximumSizeBox.Width = 70;
            maximumSizeBox.ValueChanged += (sender, e) => ApplyChange();
            AddRow(table, StringResources.ImageMaximumSize, maximumSizeBox, null);

            hidesOverlaysBox.Text = StringResources.ImageHidesOverlays;
            hidesOverlaysBox.AutoSize = true;
            hidesOverlaysBox.CheckedChanged += (sender, e) => ApplyChange();
            // full width: in the value column the (German) text was cut off
            table.Controls.Add(hidesOverlaysBox, 0, table.RowCount);
            table.SetColumnSpan(hidesOverlaysBox, 3);
            table.RowCount++;

            // the thumbnail takes the remaining space, the full width
            m_Thumbnail.View.Dock = DockStyle.Fill;
            table.Controls.Add(m_Thumbnail.View, 0, table.RowCount);
            table.SetColumnSpan(m_Thumbnail.View, 3);
            table.RowCount++;
            for (int i = 0; i < table.RowCount - 1; ++i)
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Controls.Add(table);
            ClientSize = new System.Drawing.Size(500, 450);
            AcceptImageDrops(this);
        }

        /// <summary>
        /// Drag events don't bubble up to the parent, so every control takes the drop.
        /// </summary>
        private void AcceptImageDrops(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += ImageDragOver;
            control.DragOver += ImageDragOver;
            control.DragDrop += ImageDragDrop;
            foreach (Control child in control.Controls)
                AcceptImageDrops(child);
        }

        /// <returns>The dropped image's path relative to the images directory, or null.</returns>
        private static String GetDroppedImagePath(DragEventArgs e)
        {
            FileDragInfo info = e.Data.GetData(typeof(FileDragInfo)) as FileDragInfo;
            if (info == null || info.DraggedItems == null || info.DraggedItems.Count == 0)
                return null;
            DraggedItem item = info.DraggedItems[0];
            if (!Actions.FileTypes.MaySetImageFile(info.DraggedItems.Count, item.ItemType, item.NodeType == DraggedItemType.File))
                return null;
            return item.RelativePath;
        }

        private void ImageDragOver(object sender, DragEventArgs e)
        {
            bool accept = (e.AllowedEffect & DragDropEffects.Copy) != 0 && GetDroppedImagePath(e) != null;
            e.Effect = accept ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void ImageDragDrop(object sender, DragEventArgs e)
        {
            String relativePath = GetDroppedImagePath(e);
            // the same file again would only add an empty undo step
            if (relativePath == null || relativePath == m_Element.FilePath)
                return;
            // the change notifications update this editor (file, thumbnail, title)
            Actions.Actions.Instance.AddNew(new Actions.ImageFileDroppedAction(m_Element, m_ModeElement, relativePath,
                StringResources.NewImage), m_Project);
        }

        private static void AddRow(TableLayoutPanel table, String caption, Control control, Control extra)
        {
            Label label = new Label();
            label.Text = caption;
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left;
            int row = table.RowCount;
            table.Controls.Add(label, 0, row);
            table.Controls.Add(control, 1, row);
            if (extra != null)
                table.Controls.Add(extra, 2, row);
            table.RowCount++;
        }

        private void Update(int elementId, Actions.ElementChanges.ChangeType changeType)
        {
            if (!listen || elementId != m_Element.Id)
                return;
            listen = false;
            if (changeType == Actions.ElementChanges.ChangeType.Renamed)
            {
                Text = m_Element.Title;
                nameBox.Text = m_Element.Title;
            }
            else if (changeType == Actions.ElementChanges.ChangeType.Changed)
            {
                ShowValues();
            }
            else if (changeType == Actions.ElementChanges.ChangeType.Removed)
            {
                Close();
            }
            listen = true;
        }

        private void ShowValues()
        {
            ShowFile();
            layerBox.SelectedIndex = m_Element.Layer == ImageLayer.Overlay ? 1 : 0;
            fitModeBox.SelectedIndex = (int)m_Element.FitMode;
            maximumSizeBox.Value = m_Element.MaximumSizePercent;
            hidesOverlaysBox.Checked = m_Element.HidesOverlays;
            EnableLayerOptions();
        }

        /// <summary>
        /// The maximum size applies only to overlays, hiding overlays only to backgrounds.
        /// </summary>
        private void EnableLayerOptions()
        {
            bool isOverlay = layerBox.SelectedIndex == 1;
            maximumSizeBox.Enabled = isOverlay;
            hidesOverlaysBox.Enabled = !isOverlay;
        }

        private void ApplyChange()
        {
            ApplyChange(m_Element.FilePath);
        }

        private void ApplyChange(String filePath)
        {
            if (!listen)
                return;
            listen = false;
            ImageLayer layer = layerBox.SelectedIndex == 1 ? ImageLayer.Overlay : ImageLayer.Background;
            ImageFitMode fitMode = (ImageFitMode)fitModeBox.SelectedIndex;
            Actions.Actions.Instance.AddNew(new Actions.ImageEffectChangeAction(m_Element, filePath, layer, fitMode,
                (int)maximumSizeBox.Value, hidesOverlaysBox.Checked), m_Project);
            ShowFile();
            EnableLayerOptions();
            listen = true;
        }

        private void ShowFile()
        {
            // without a file, the (read-only) box says how to set one
            bool hasFile = !String.IsNullOrEmpty(m_Element.FilePath);
            fileBox.Text = hasFile ? m_Element.FilePath : StringResources.ImageFileDropHint;
            fileBox.ForeColor = hasFile ? System.Drawing.SystemColors.WindowText : System.Drawing.SystemColors.GrayText;
            // shown as on the image screen: its shape, the layer, fit mode and size
            m_Thumbnail.View.ScreenSize = Ares.CommonGUI.ScreenSelection.PreviewSize(Ares.CommonGUI.ScreenCandidate.ReadAttached(),
                Ares.Settings.Settings.Instance.ImageDisplayScreen);
            m_Thumbnail.ShowImage(Ares.Settings.Settings.Instance.ImagesDirectory, m_Element);
        }

        /// <summary>
        /// Lets the user choose an image inside the images directory. Returns its
        /// path relative to that directory, or null if cancelled or refused.
        /// </summary>
        internal static String SelectImageFile(IWin32Window owner)
        {
            String imagesDirectory = Ares.Settings.Settings.Instance.ImagesDirectory;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = StringResources.ImageFilesFilter + "|" + ImageFiles.FileDialogPattern;
                dialog.InitialDirectory = imagesDirectory;
                if (dialog.ShowDialog(owner) != DialogResult.OK)
                    return null;
                String relativePath;
                if (!ImageFiles.TryGetRelativePath(imagesDirectory, dialog.FileName, out relativePath))
                {
                    MessageBox.Show(owner, String.Format(StringResources.ImageOutsideImagesDirectory, imagesDirectory),
                        StringResources.Ares, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return null;
                }
                return relativePath;
            }
        }

        private void nameBox_TextChanged(object sender, EventArgs e)
        {
            if (!listen)
                return;
            String newName = nameBox.Text;
            listen = false;
            Actions.ElementRenamedAction action = Actions.Actions.Instance.LastAction as Actions.ElementRenamedAction;
            if (action != null && action.Element == m_Element)
            {
                action.SetName(newName);
                action.Do(m_Project);
            }
            else
            {
                Actions.Actions.Instance.AddNew(new Actions.ElementRenamedAction(m_Element, m_ModeElement, newName), m_Project);
            }
            Text = newName;
            listen = true;
        }
    }
}
