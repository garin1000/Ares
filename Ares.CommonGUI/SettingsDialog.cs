/*
 Copyright (c) 2015 [Joerg Ruedenauer]
 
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
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Ares.Settings;

namespace Ares.CommonGUI
{
    public partial class SettingsDialog : Form
    {
        private List<ISettingsDialogPage> m_Pages = new System.Collections.Generic.List<ISettingsDialogPage>();

        public SettingsDialog(Ares.Settings.Settings settings, BasicSettings basicSettings)
        {
            InitializeComponent();
            AddImagesDirectoryRow();
            musicDirLabel.Text = settings.MusicDirectory;
            soundDirLabel.Text = settings.SoundDirectory;
            imagesDirLabel.Text = settings.ImagesDirectory;
            if (basicSettings.UserSettingsLocation == BasicSettings.SettingsLocation.Custom)
            {
                otherDirButton.Checked = true;
            }
            else if (basicSettings.UserSettingsLocation == BasicSettings.SettingsLocation.AppDir && BasicSettings.IsAppDirAllowed())
            {
                appDirButton.Checked = true;
            }
            else
            {
                userDirButton.Checked = true;
            }
            otherDirLabel.Text = basicSettings.CustomSettingsDirectory;
            userDirLabel.Text = basicSettings.GetSettingsDir(BasicSettings.SettingsLocation.AppDataDir);
            appDirLabel.Text = basicSettings.GetSettingsDir(BasicSettings.SettingsLocation.AppDir);
            appDirButton.Enabled = BasicSettings.IsAppDirAllowed();
            updateCheckBox.Checked = settings.CheckForUpdate;
            m_Settings = settings;
            m_BasicSettings = basicSettings;
        }

        private PathLabel imagesDirLabel;

        /// <summary>
        /// The images directory below the sounds directory. Built in code from
        /// the sounds row (the layout is localized in the resx files); the
        /// directories box and the dialog grow by one row.
        /// </summary>
        private void AddImagesDirectoryRow()
        {
            int rowHeight = soundDirLabel.Top - musicDirLabel.Top;

            Label caption = new Label();
            caption.AutoSize = true;
            caption.Location = new Point(label2.Left, label2.Top + rowHeight);
            caption.Text = StringResources.ImagesDirectory;
            caption.UseCompatibleTextRendering = true;
            caption.TabIndex = 6;

            imagesDirLabel = new PathLabel();
            imagesDirLabel.Name = "imagesDirLabel";
            imagesDirLabel.Bounds = BelowOf(soundDirLabel, rowHeight);
            imagesDirLabel.Anchor = soundDirLabel.Anchor;
            imagesDirLabel.UseCompatibleTextRendering = true;
            imagesDirLabel.TabIndex = 7;

            Button selectImagesButton = new Button();
            selectImagesButton.Name = "selectImagesButton";
            selectImagesButton.Bounds = BelowOf(selectSoundButton, rowHeight);
            selectImagesButton.Anchor = selectSoundButton.Anchor;
            selectImagesButton.Text = selectSoundButton.Text;
            selectImagesButton.UseCompatibleTextRendering = true;
            selectImagesButton.UseVisualStyleBackColor = true;
            selectImagesButton.TabIndex = 8;
            selectImagesButton.Click += (sender, e) => SelectDirectory(imagesDirLabel);

            foreach (Control control in groupBox2.Parent.Controls)
            {
                if (control != groupBox2 && control.Top >= groupBox2.Bottom)
                    control.Top += rowHeight;
            }
            groupBox2.Height += rowHeight;
            groupBox2.Controls.Add(caption);
            groupBox2.Controls.Add(imagesDirLabel);
            groupBox2.Controls.Add(selectImagesButton);
            // height first: a larger minimum alone would already enlarge the dialog
            Height += rowHeight;
            MinimumSize = new Size(MinimumSize.Width, MinimumSize.Height + rowHeight);
        }

        private static Rectangle BelowOf(Control control, int distance)
        {
            Rectangle bounds = control.Bounds;
            bounds.Offset(0, distance);
            return bounds;
        }

        public void AddPage(ISettingsDialogPage page)
        {
            TabPage tabPage = new TabPage(page.PageTitle);
            tabPage.Controls.Add(page.Page);
            page.Page.Dock = DockStyle.Fill;
            tabControl.TabPages.Add(tabPage);
            m_Pages.Add(page);
        }

        private static int s_lastPage = -1;

        public void SetVisiblePage(int index)
        {
            if (index == -1)
                index = s_lastPage;
            if (index < 0 || index >= tabControl.TabPages.Count)
                index = 0;
            tabControl.SelectedIndex = index;
        }

        private void okButton_Click(object sender, EventArgs e)
        {
            s_lastPage = tabControl.SelectedIndex;

            foreach (var page in m_Pages)
            {
                page.OnConfirm();
            }

            if (otherDirButton.Checked)
            {
                if (String.IsNullOrEmpty(otherDirLabel.Text))
                {
                    MessageBox.Show(this, StringResources.NeedDirectory, "Ares", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    DialogResult = DialogResult.None;
                    return;
                }
                m_BasicSettings.UserSettingsLocation = BasicSettings.SettingsLocation.Custom;
            }
            else if (appDirButton.Checked && BasicSettings.IsAppDirAllowed())
            {
                m_BasicSettings.UserSettingsLocation = BasicSettings.SettingsLocation.AppDir;
            }
            else
            {
                m_BasicSettings.UserSettingsLocation = BasicSettings.SettingsLocation.AppDataDir;
            }
            m_Settings.MusicDirectory = musicDirLabel.Text;
            m_Settings.SoundDirectory = soundDirLabel.Text;
            m_Settings.ImagesDirectory = imagesDirLabel.Text;
            m_Settings.CheckForUpdate = updateCheckBox.Checked;
            m_BasicSettings.CustomSettingsDirectory = otherDirLabel.Text;
            m_Settings.Commit();
        }

        private Ares.Settings.Settings m_Settings { get; set; }
        private BasicSettings m_BasicSettings { get; set; }

        private void selectMusicButton_Click(object sender, EventArgs e)
        {
            SelectDirectory(musicDirLabel);
        }

        private void SelectDirectory(Label label)
        {
            folderBrowserDialog.SelectedPath = label.Text;
            if (folderBrowserDialog.ShowDialog(this) == System.Windows.Forms.DialogResult.OK)
            {
                label.Text = folderBrowserDialog.SelectedPath;
            }
        }

        private void selectSoundButton_Click(object sender, EventArgs e)
        {
            SelectDirectory(soundDirLabel);
        }

        private void selectOtherDirButton_Click(object sender, EventArgs e)
        {
            SelectDirectory(otherDirLabel);
        }
    }

    public interface ISettingsDialogPage
    {
        Control Page { get; }
        String PageTitle { get; }
        void OnConfirm();
    }
}
