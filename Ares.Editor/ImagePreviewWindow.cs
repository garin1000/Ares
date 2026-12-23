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
using Ares.CommonGUI;

namespace Ares.Editor
{
    /// <summary>
    /// Shows what the image screen would show while elements are played in
    /// the Editor. Built in code (no designer file). The main form connects
    /// the view to playback.
    /// </summary>
    class ImagePreviewWindow : ToolWindow
    {
        public ImagePreviewWindow()
        {
            Text = StringResources.ImagePreview;

            View = new ImageCompositionView();
            View.Dock = DockStyle.Fill;
            // shaped like the image screen, so fit modes look as they will there
            View.ScreenSize = ScreenSelection.PreviewSize(ScreenCandidate.ReadAttached(), Ares.Settings.Settings.Instance.ImageDisplayScreen);

            ToolStrip toolStrip = new ToolStrip();
            toolStrip.Dock = DockStyle.Top;
            toolStrip.Items.Add(new ToolStripButton(StringResources.HideAllImages, null,
                (sender, e) => Ares.Playing.PlayingModule.ProjectPlayer.HideAllImages()));

            Controls.Add(View);
            Controls.Add(toolStrip);
        }

        public ImageCompositionView View { get; private set; }

        protected override string GetPersistString()
        {
            return "ImagePreview";
        }
    }
}
