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
using Avalonia.Interactivity;
using Ares.CommonGUI;
using Ares.Players;

namespace Ares.Player
{
    /// <summary>
    /// The image screen of the Player. The screen showing the Player's window
    /// never shows the images.
    /// </summary>
    partial class Player : IImageControlClient
    {
        private ImageDisplay m_ImageDisplay;

        /// <summary>After the settings were read, before a project is opened and the network starts.</summary>
        private void StartImageDisplay()
        {
            // closed while a start-up message box was open: the image window would keep the process alive
            if (m_ShutdownDone)
                return;
            m_ImageDisplay = new ImageDisplay(ImageErrorOccurred, ImageScreensChanged);
            UpdateExcludedScreen();
            PositionChanged += (sender, e) => UpdateExcludedScreen();
            Resized += (sender, e) => UpdateExcludedScreen();
            PropertyChanged += (sender, e) =>
            {
                if (e.Property == WindowStateProperty || e.Property == IsVisibleProperty)
                    UpdateExcludedScreen();
            };
        }

        /// <summary>Before the settings are written; the image window closes with it.</summary>
        private void StopImageDisplay()
        {
            ImageDisplay display = m_ImageDisplay;
            if (display == null)
                return;
            m_ImageDisplay = null;
            display.CopyChoiceToSettings();
            display.Dispose();
        }

        /// <summary>
        /// The Editor's settings replaced the Player's: the Player owns the
        /// screen choice. If the Editor's copy was behind, it gets the choice,
        /// or it would write its older copy back on exit.
        /// </summary>
        private void KeepImageChoiceInSettings()
        {
            ImageDisplay display = m_ImageDisplay;
            if (display != null && display.CopyChoiceToSettings())
                Settings.Settings.Instance.Commit();
        }

        private void UpdateExcludedScreen()
        {
            ImageDisplay display = m_ImageDisplay;
            if (display != null && display.SetExcludedScreen(WindowScreen()))
                InformClientOfImages();
        }

        private String WindowScreen()
        {
            Avalonia.Platform.Screen screen = Screens != null ? Screens.ScreenFromWindow(this) : null;
            String screenId = screen != null ? ScreenCandidate.FromScreen(screen).Id : null;
            return ScreenSelection.WindowScreen(IsVisible, WindowState == WindowState.Minimized, screenId);
        }

        /// <summary>The page shows the current choice, also one made by a controller.</summary>
        private void AddImagesSettingsPage(SettingsDialog dialog)
        {
            ImageDisplay display = m_ImageDisplay;
            if (display == null)
                return;
            dialog.AddPage(new ImagesSettingsPage(display.GetScreens(), (enabled, screenId) =>
            {
                display.SetDisplay(enabled, screenId);
                // at once: the network restarts only later, after the other settings
                InformClientOfImages();
            }));
        }

        private void HideImagesButton_Click(object sender, RoutedEventArgs e)
        {
            HideAllImages();
        }

        /// <summary>From a controller (network thread).</summary>
        public void SetImageDisplay(bool enabled, String screenId)
        {
            Ui.Post(() =>
            {
                ImageDisplay display = m_ImageDisplay;
                if (display == null || m_Closed)
                    return;
                if (screenId == null)
                    display.SetEnabled(enabled);
                else
                    display.SetDisplay(enabled, screenId);
                InformClientOfImages();
            });
        }

        /// <summary>From the button, the menu or a controller (any thread).</summary>
        public void HideAllImages()
        {
            Ares.Playing.PlayingModule.ProjectPlayer.HideAllImages();
        }

        /// <summary>Called on the UI thread.</summary>
        private void ImageErrorOccurred(String message)
        {
            Messages.AddMessage(MessageType.Error, message);
            if (m_Network != null)
                m_Network.ErrorOccurred(-1, message);
        }

        /// <summary>Called on the UI thread: a screen was attached or removed, the window may be on another one now.</summary>
        private void ImageScreensChanged()
        {
            ImageDisplay display = m_ImageDisplay;
            if (display == null)
                return;
            display.SetExcludedScreen(WindowScreen());
            InformClientOfImages();
        }

        /// <summary>The current choice and screens to the controllers (with the whole state and after changes).</summary>
        private void InformClientOfImages()
        {
            ImageDisplay display = m_ImageDisplay;
            INetworks network = m_Network;
            if (display == null || network == null)
                return;
            ImageScreenChoice choice = display.GetScreens();
            List<ImageScreenInfo> screens = new List<ImageScreenInfo>();
            foreach (ImageScreenOption screen in choice.Screens)
            {
                screens.Add(new ImageScreenInfo(screen.Id, screen.Name, screen.Width, screen.Height, screen.IsPrimary, screen.IsSelectable, screen.IsSelected));
            }
            network.InformClientOfImages(new ImageScreens(choice.Enabled, choice.ScreenId, screens));
        }
    }
}
