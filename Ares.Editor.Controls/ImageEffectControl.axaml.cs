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
using Avalonia.Controls;
using Avalonia.VisualTree;
using Ares.CommonGUI;
using Ares.Data;
using Size = System.Drawing.Size;

namespace Ares.Editor.ElementEditors
{
    /// <summary>
    /// The values of an image element, with a preview. Every change is its own
    /// undo step. Call Close when the editor closes.
    /// </summary>
    public partial class ImageEffectControl : UserControl
    {
        private readonly Func<Size> m_PreviewScreenSize;
        private IImageEffect m_Element;
        private IModeElement m_ModeElement;
        private IProject m_Project;
        private bool m_Listening;
        private bool listen = true;

        public ImageEffectControl()
            // errors aren't shown: missing files are listed in the error window, and an
            // unreadable file is reported when it is played
            : this(new ImageThumbnail(errorMessage => { }), null)
        {
        }

        /// <param name="previewScreenSize">size of the screen the preview imitates; null: from the attached screens</param>
        internal ImageEffectControl(ImageThumbnail thumbnail, Func<Size> previewScreenSize)
        {
            InitializeComponent();
            Thumbnail = thumbnail;
            m_PreviewScreenSize = previewScreenSize ?? ReadPreviewScreenSize;
            previewHost.Child = thumbnail.View;
            layerBox.SelectionChanged += (sender, e) => ApplyChange();
            fitModeBox.SelectionChanged += (sender, e) => ApplyChange();
            maximumSizeBox.ValueChanged += (sender, e) => ApplyChange();
            hidesOverlaysBox.IsCheckedChanged += (sender, e) => ApplyChange();
        }

        internal ImageThumbnail Thumbnail { get; private set; }

        public void SetElement(IImageEffect element, IProject project, IModeElement modeElement)
        {
            if (m_Element != null && m_Listening)
            {
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
                m_Listening = false;
            }
            m_Element = element;
            m_ModeElement = modeElement;
            m_Project = project;
            ShowValues();
            if (m_Element != null && this.IsAttachedToVisualTree())
            {
                Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                m_Listening = true;
            }
        }

        /// <summary>
        /// Sets a file dropped onto the editor (path relative to the images
        /// directory). False if it is the element's file already.
        /// </summary>
        public bool DropImage(String relativePath, String defaultTitle)
        {
            // the same file again would only add an empty undo step
            if (m_Element == null || String.IsNullOrEmpty(relativePath) || relativePath == m_Element.FilePath)
                return false;
            Actions.Actions.Instance.AddNew(new Actions.ImageFileDroppedAction(m_Element, m_ModeElement, relativePath, defaultTitle), m_Project);
            ShowValues();
            return true;
        }

        public void Close()
        {
            if (m_Element != null && m_Listening)
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
            m_Listening = false;
            Thumbnail.Dispose();
        }

        // Listens to element changes only while shown; the element may have changed in between.
        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (m_Element != null && !m_Listening)
            {
                Actions.ElementChanges.Instance.AddListener(m_Element.Id, Update);
                m_Listening = true;
                ShowValues();
            }
        }

        protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (m_Element != null && m_Listening)
                Actions.ElementChanges.Instance.RemoveListener(m_Element.Id, Update);
            m_Listening = false;
        }

        private void Update(int elementId, Actions.ElementChanges.ChangeType changeType)
        {
            if (listen && changeType == Actions.ElementChanges.ChangeType.Changed)
                ShowValues();
        }

        private void ShowValues()
        {
            if (m_Element == null)
                return;
            listen = false;
            fileBox.Text = m_Element.FilePath;
            layerBox.SelectedIndex = m_Element.Layer == ImageLayer.Overlay ? 1 : 0;
            fitModeBox.SelectedIndex = (int)m_Element.FitMode;
            maximumSizeBox.Value = m_Element.MaximumSizePercent;
            hidesOverlaysBox.IsChecked = m_Element.HidesOverlays;
            EnableLayerOptions();
            ShowPreview();
            listen = true;
        }

        /// <summary>
        /// The maximum size applies only to overlays, hiding overlays only to backgrounds.
        /// </summary>
        private void EnableLayerOptions()
        {
            bool isOverlay = layerBox.SelectedIndex == 1;
            maximumSizeBox.IsEnabled = isOverlay;
            hidesOverlaysBox.IsEnabled = !isOverlay;
        }

        /// <summary>Shown as on the image screen: its shape, the layer, fit mode and size.</summary>
        private void ShowPreview()
        {
            Thumbnail.View.ScreenSize = m_PreviewScreenSize();
            Thumbnail.ShowImage(Ares.Settings.Settings.Instance.ImagesDirectory, m_Element);
        }

        private Size ReadPreviewScreenSize()
        {
            TopLevel topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null || topLevel.Screens == null)
                return Size.Empty;
            IList<ScreenCandidate> screens = ScreenCandidate.FromScreens(topLevel.Screens.All);
            return ScreenSelection.PreviewSize(screens, Ares.Settings.Settings.Instance.ImageDisplayScreen);
        }

        private void ApplyChange()
        {
            if (!listen || m_Element == null)
                return;
            ImageLayer layer = layerBox.SelectedIndex == 1 ? ImageLayer.Overlay : ImageLayer.Background;
            ImageFitMode fitMode = fitModeBox.SelectedIndex >= 0 ? (ImageFitMode)fitModeBox.SelectedIndex : m_Element.FitMode;
            // an emptied box keeps the stored size
            int maximumSize = maximumSizeBox.Value.HasValue ? (int)Math.Round(maximumSizeBox.Value.Value) : m_Element.MaximumSizePercent;
            bool hidesOverlays = hidesOverlaysBox.IsChecked == true;
            listen = false;
            try
            {
                EnableLayerOptions();
                bool othersUnchanged = layer == m_Element.Layer && fitMode == m_Element.FitMode && hidesOverlays == m_Element.HidesOverlays;
                bool changed = !othersUnchanged || maximumSize != m_Element.MaximumSizePercent;
                if (changed && !(othersUnchanged && ContinueSizeChange(maximumSize)))
                {
                    Actions.Actions.Instance.AddNew(new Actions.ImageEffectChangeAction(m_Element, m_Element.FilePath, layer, fitMode,
                        maximumSize, hidesOverlays), m_Project);
                }
                // the box shows what is stored (rounded, or again after it was emptied)
                if (maximumSizeBox.Value != m_Element.MaximumSizePercent)
                    maximumSizeBox.Value = m_Element.MaximumSizePercent;
                ShowPreview();
            }
            finally
            {
                listen = true;
            }
        }

        /// <summary>
        /// A size typed digit by digit is one undo step: it goes on in the last
        /// change if that set only this element's size.
        /// </summary>
        private bool ContinueSizeChange(int maximumSize)
        {
            Actions.ImageEffectChangeAction last = Actions.Actions.Instance.LastAction as Actions.ImageEffectChangeAction;
            if (last == null || last.Image != m_Element || !last.ChangesOnlyMaximumSize)
                return false;
            last.SetMaximumSize(maximumSize);
            last.Do(m_Project);
            return true;
        }
    }
}
