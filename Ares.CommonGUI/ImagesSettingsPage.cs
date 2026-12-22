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

namespace Ares.CommonGUI
{
    /// <summary>
    /// Settings page for the images directory and, in players, the screen
    /// showing the images. Built in code, no designer.
    /// </summary>
    public class ImagesSettingsPage : ISettingsDialogPage
    {
        private readonly Ares.Settings.Settings m_Settings;
        private readonly TableLayoutPanel m_Page;
        private readonly TextBox m_DirectoryBox;
        // only with the screen choice
        private readonly CheckBox m_ShowBox;
        private readonly ComboBox m_ScreenBox;

        public ImagesSettingsPage(Ares.Settings.Settings settings)
        {
            m_Settings = settings;

            m_Page = new TableLayoutPanel();
            m_Page.ColumnCount = 3;
            m_Page.RowCount = 2;
            m_Page.Padding = new Padding(6);
            m_Page.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            m_Page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            m_Page.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            m_Page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            m_Page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label caption = new Label();
            caption.Text = StringResources.ImagesDirectory;
            caption.AutoSize = true;
            caption.Anchor = AnchorStyles.Left;

            m_DirectoryBox = new TextBox();
            m_DirectoryBox.ReadOnly = true;
            m_DirectoryBox.Dock = DockStyle.Fill;
            m_DirectoryBox.Text = settings.ImagesDirectory;

            Button selectButton = new Button();
            selectButton.Text = "...";
            selectButton.AutoSize = true;
            selectButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            selectButton.Click += (sender, e) => SelectDirectory();

            m_Page.Controls.Add(caption, 0, 0);
            m_Page.Controls.Add(m_DirectoryBox, 1, 0);
            m_Page.Controls.Add(selectButton, 2, 0);
        }

        /// <summary>
        /// With the choice of the screen showing the images (players). Only
        /// selectable screens are offered; a configured screen that isn't
        /// attached now stays configured unless another one is chosen.
        /// </summary>
        public ImagesSettingsPage(Ares.Settings.Settings settings, IList<ScreenCandidate> screens, String excludedDeviceName)
            : this(settings)
        {
            m_ShowBox = new CheckBox();
            m_ShowBox.Text = StringResources.ShowImagesOnScreen;
            m_ShowBox.AutoSize = true;
            m_ShowBox.Anchor = AnchorStyles.Left;
            m_ShowBox.Checked = settings.ImageDisplayEnabled;

            m_ScreenBox = new ComboBox();
            m_ScreenBox.DropDownStyle = ComboBoxStyle.DropDownList;
            m_ScreenBox.Dock = DockStyle.Fill;
            foreach (ScreenCandidate screen in screens)
            {
                if (!ScreenSelection.IsSelectable(screen, excludedDeviceName))
                    continue;
                int index = m_ScreenBox.Items.Add(new ScreenItem(screen));
                if (String.Equals(screen.DeviceName, settings.ImageDisplayScreen, StringComparison.OrdinalIgnoreCase))
                    m_ScreenBox.SelectedIndex = index;
            }

            m_Page.RowCount = 3;
            m_Page.RowStyles.Insert(1, new RowStyle(SizeType.AutoSize));
            m_Page.Controls.Add(m_ShowBox, 0, 1);
            m_Page.Controls.Add(m_ScreenBox, 1, 1);
        }

        private sealed class ScreenItem
        {
            public ScreenItem(ScreenCandidate screen)
            {
                DeviceName = screen.DeviceName;
                m_Text = String.Format("{0} ({1} x {2})", screen.DeviceName, screen.Bounds.Width, screen.Bounds.Height);
            }

            private readonly String m_Text;

            public String DeviceName { get; private set; }

            public override String ToString()
            {
                return m_Text;
            }
        }

        public Control Page
        {
            get { return m_Page; }
        }

        public String PageTitle
        {
            get { return StringResources.ImagesPageTitle; }
        }

        public void OnConfirm()
        {
            m_Settings.ImagesDirectory = m_DirectoryBox.Text;
            if (m_ShowBox == null)
                return;
            m_Settings.ImageDisplayEnabled = m_ShowBox.Checked;
            ScreenItem chosen = m_ScreenBox.SelectedItem as ScreenItem;
            if (chosen != null)
                m_Settings.ImageDisplayScreen = chosen.DeviceName;
        }

        private void SelectDirectory()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.SelectedPath = m_DirectoryBox.Text;
                if (dialog.ShowDialog(m_Page.FindForm()) == DialogResult.OK)
                {
                    m_DirectoryBox.Text = dialog.SelectedPath;
                }
            }
        }
    }
}
