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
using Avalonia;
using Avalonia.Controls;
using Ares.CommonGUI;
using Size = System.Drawing.Size;

namespace Ares.Editor
{
    /// <summary>
    /// Shows what the image screen would show while elements are played in
    /// the Editor. Images are decoded only while the window is visible: the
    /// window is the playback's image display while it is in the visual tree
    /// (not while hidden or behind another tab).
    /// </summary>
    partial class ImagePreviewWindow : DockContent
    {
        private readonly ImageCompositionView m_View = new ImageCompositionView();
        private ImageDisplayFanOut m_Display;

        public ImagePreviewWindow()
            : this(error => { })
        {
        }

        /// <param name="reportError">UI thread</param>
        public ImagePreviewWindow(Action<String> reportError)
        {
            InitializeComponent();
            HideOnClose = true;
            ShowHint = DockState.DockRight;
            Text = StringResources.ImagePreview;
            viewHost.Child = m_View;
            m_Display = new ImageDisplayFanOut(Ares.Playing.PlayingModule.GetImageComposition, reportError, DecodeLimit);
            m_Display.AddView(m_View);
            hideButton.Click += (sender, e) => Ares.Playing.PlayingModule.ProjectPlayer.HideAllImages();
        }

        public const String LayoutId = "ImagePreview";

        public override string PersistString
        {
            get { return LayoutId; }
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (m_Display == null)
                return;
            RefreshScreenSize();
            Ares.Playing.PlayingModule.SetImageDisplay(m_Display);
            // the current composition, not only the next change
            m_Display.CompositionChanged();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            Ares.Playing.PlayingModule.SetImageDisplay(null);
            base.OnDetachedFromVisualTree(e);
        }

        /// <summary>
        /// Shaped like the image screen, so fit modes look as they will there;
        /// again when the settings name another screen.
        /// </summary>
        public void RefreshScreenSize()
        {
            m_View.ScreenSize = ScreenSelection.PreviewSize(ReadScreens(), Ares.Settings.Settings.Instance.ImageDisplayScreen);
        }

        /// <summary>At the end of the program.</summary>
        public void DisposeDisplay()
        {
            if (m_Display == null)
                return;
            Ares.Playing.PlayingModule.SetImageDisplay(null);
            m_Display.Dispose();
            m_Display = null;
        }

        private Size DecodeLimit()
        {
            return ScreenSelection.DecodeLimit(ReadScreens());
        }

        private IList<ScreenCandidate> ReadScreens()
        {
            TopLevel topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null || topLevel.Screens == null)
                return new List<ScreenCandidate>();
            return ScreenCandidate.FromScreens(topLevel.Screens.All);
        }
    }
}
