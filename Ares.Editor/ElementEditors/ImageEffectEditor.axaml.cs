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
using Avalonia.Controls;
using Avalonia.Input;
using Ares.Data;

namespace Ares.Editor.ElementEditors
{
    /// <summary>
    /// Editor for an image element: its name, and the ImageEffectControl. The
    /// file is set by dragging it from the Image File Explorer onto the editor.
    /// </summary>
    partial class ImageEffectEditor : EditorBase
    {
        private IImageEffect m_Element;
        private IModeElement m_ModeElement;
        private IProject m_Project;
        private bool listen = true;

        public ImageEffectEditor()
        {
            InitializeComponent();
            nameBox.TextChanged += nameBox_TextChanged;
            DragDrop.SetAllowDrop(this, true);
            AddHandler(DragDrop.DragEnterEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(ImageDragOver));
            AddHandler(DragDrop.DragOverEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(ImageDragOver));
            AddHandler(DragDrop.DropEvent, Ares.CommonGUI.Ui.Guarded<DragEventArgs>(ImageDragDrop));
        }

        public void SetElement(IImageEffect element, IProject project, IModeElement modeElement)
        {
            ElementId = element.Id;
            m_Element = element;
            m_ModeElement = modeElement;
            m_Project = project;
            imageControl.SetElement(element, project, modeElement);
            Update(m_Element.Id, Actions.ElementChanges.ChangeType.Renamed);
            Actions.ElementChanges.Instance.AddListener(ElementId, Update);
        }

        /// <summary>
        /// The editor was first opened without the mode element (e.g. through
        /// a link): renames from now on rename the mode element too.
        /// </summary>
        public void AdoptModeElement(IModeElement modeElement)
        {
            if (m_ModeElement != null || modeElement == null || m_Element == null)
                return;
            m_ModeElement = modeElement;
            imageControl.SetElement(m_Element, m_Project, modeElement);
        }

        protected override void OnClosed()
        {
            if (m_Element != null)
                Actions.ElementChanges.Instance.RemoveListener(ElementId, Update);
            imageControl.Close();
            base.OnClosed();
        }

        private void Update(int elementId, Actions.ElementChanges.ChangeType changeType)
        {
            if (!listen || m_Element == null || elementId != m_Element.Id)
                return;
            if (changeType == Actions.ElementChanges.ChangeType.Renamed)
            {
                listen = false;
                this.Text = m_Element.Title;
                nameBox.Text = m_Element.Title;
                listen = true;
            }
            else if (changeType == Actions.ElementChanges.ChangeType.Removed)
            {
                Close();
            }
        }

        /// <returns>The dragged image's path relative to the images directory, or null.</returns>
        private static String GetDraggedImagePath(DragEventArgs e)
        {
            FileDragInfo info = e.DataTransfer.TryGetValue(DragAndDrop.FileDragFormat);
            if (info == null || info.DraggedItems == null || info.DraggedItems.Count == 0)
                return null;
            DraggedItem item = info.DraggedItems[0];
            if (!Actions.FileTypes.MaySetImageFile(info.DraggedItems.Count, item.ItemType, item.NodeType == DraggedItemType.File))
                return null;
            return item.RelativePath;
        }

        private void ImageDragOver(object sender, DragEventArgs e)
        {
            e.DragEffects = GetDraggedImagePath(e) != null ? e.DragEffects & DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void ImageDragDrop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            String relativePath = GetDraggedImagePath(e);
            if (relativePath == null)
            {
                e.DragEffects = DragDropEffects.None;
                return;
            }
            // only copy: the source must never delete the file
            e.DragEffects = DragDropEffects.Copy;
            imageControl.DropImage(relativePath, StringResources.NewImage);
        }

        private void nameBox_TextChanged(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (!listen)
                return;
            String newName = nameBox.Text;
            // Avalonia raises TextChanged after the text was set, also for changes by the program
            if (m_Element == null || newName == m_Element.Title)
                return;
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
            this.Text = newName;
            listen = true;
        }
    }
}
