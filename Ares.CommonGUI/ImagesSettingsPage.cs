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
    /// Settings page of the WinForms Player for the screen showing the images
    /// (the images directory is on the general page). Built in code, no
    /// designer. Only selectable screens are offered; a configured screen that
    /// isn't attached now stays configured unless another one is chosen.
    /// </summary>
    public class ImagesSettingsPage : ISettingsDialogPage
    {
        private readonly Ares.Settings.Settings m_Settings;
        private readonly TableLayoutPanel m_Page;
        private readonly CheckBox m_ShowBox;
        private readonly ComboBox m_ScreenBox;

        public ImagesSettingsPage(Ares.Settings.Settings settings, IList<ScreenCandidate> screens, String excludedDeviceName)
        {
            m_Settings = settings;

            m_Page = new TableLayoutPanel();
            m_Page.ColumnCount = 2;
            m_Page.RowCount = 2;
            m_Page.Padding = new Padding(6);
            m_Page.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            m_Page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            m_Page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            m_Page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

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

            m_Page.Controls.Add(m_ShowBox, 0, 0);
            m_Page.Controls.Add(m_ScreenBox, 1, 0);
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
            m_Settings.ImageDisplayEnabled = m_ShowBox.Checked;
            ScreenItem chosen = m_ScreenBox.SelectedItem as ScreenItem;
            if (chosen != null)
                m_Settings.ImageDisplayScreen = chosen.DeviceName;
        }
    }
}
