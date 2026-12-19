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

namespace Ares.CommonGUI
{
    /// <summary>
    /// Settings page for the images directory. Built in code, no designer.
    /// </summary>
    public class ImagesSettingsPage : ISettingsDialogPage
    {
        private readonly Ares.Settings.Settings m_Settings;
        private readonly TableLayoutPanel m_Page;
        private readonly TextBox m_DirectoryBox;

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
