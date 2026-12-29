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

namespace Ares.CommonGUI
{
    /// <summary>
    /// The images page of the Player's settings dialog: whether the images
    /// are shown and on which screen (the images folder is on the General
    /// page). Only selectable screens are offered; a chosen screen that isn't
    /// attached now stays chosen unless another one is selected.
    /// </summary>
    public partial class ImagesPage : UserControl
    {
        private String m_ChosenScreenId;

        public ImagesPage()
        {
            InitializeComponent();
        }

        public void SetData(ImageScreenChoice choice)
        {
            m_ChosenScreenId = choice.ScreenId;
            showCheckBox.IsChecked = choice.Enabled;
            foreach (ImageScreenOption screen in choice.Screens)
            {
                if (!screen.IsSelectable)
                    continue;
                ScreenItem item = new ScreenItem(screen);
                screenBox.Items.Add(item);
                if (screen.IsSelected)
                    screenBox.SelectedItem = item;
            }
            screenBox.IsEnabled = screenBox.ItemCount > 0;
            noScreenHint.IsVisible = screenBox.ItemCount == 0;
        }

        public bool ShowImages
        {
            get { return showCheckBox.IsChecked == true; }
        }

        /// <summary>The selected screen, else the chosen one (maybe not attached now).</summary>
        public String ScreenId
        {
            get
            {
                ScreenItem selected = screenBox.SelectedItem as ScreenItem;
                return selected != null ? selected.Id : m_ChosenScreenId;
            }
        }

        private sealed class ScreenItem
        {
            private readonly String m_Text;

            public ScreenItem(ImageScreenOption screen)
            {
                Id = screen.Id;
                m_Text = String.Format("{0} ({1} x {2})", screen.Name, screen.Width, screen.Height);
            }

            public String Id { get; private set; }

            public override String ToString()
            {
                return m_Text;
            }
        }
    }

    public class ImagesSettingsPage : ISettingsDialogPage
    {
        private readonly ImagesPage m_Page = new ImagesPage();
        private readonly Action<bool, String> m_SetDisplay;
        private readonly bool m_OldEnabled;
        private readonly String m_OldScreenId;

        /// <param name="choice">the current choice (ImageDisplay.GetScreens)</param>
        /// <param name="setDisplay">gets the confirmed choice if it was changed: enabled, screen id (ImageDisplay.SetDisplay)</param>
        public ImagesSettingsPage(ImageScreenChoice choice, Action<bool, String> setDisplay)
        {
            m_SetDisplay = setDisplay;
            m_Page.SetData(choice);
            m_OldEnabled = m_Page.ShowImages;
            m_OldScreenId = m_Page.ScreenId;
        }

        public Control Page
        {
            get { return m_Page; }
        }

        public String PageTitle
        {
            get { return UIStrings.ImagesPage_title; }
        }

        /// <summary>
        /// Only a change: a controller may have changed the choice while the
        /// dialog was open.
        /// </summary>
        public void OnConfirm()
        {
            if (m_Page.ShowImages == m_OldEnabled && m_Page.ScreenId == m_OldScreenId)
                return;
            m_SetDisplay(m_Page.ShowImages, m_Page.ScreenId);
        }
    }
}
