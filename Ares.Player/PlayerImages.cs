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
#if !MONO
using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using Ares.CommonGUI;
using Ares.Players;

namespace Ares.Player
{
    /// <summary>
    /// The image screen of the WinForms Player. The screen showing the
    /// player's window never shows the images.
    /// </summary>
    partial class Player : IImageControlClient
    {
        private ImageDisplay m_ImageDisplay;

        /// <summary>After the settings were read, before the network starts.</summary>
        private void StartImageDisplay()
        {
            m_ImageDisplay = new ImageDisplay(ImageErrorOccurred, ImageScreensChanged);
            UpdateExcludedScreen();
            LocationChanged += (sender, e) => UpdateExcludedScreen();
            SizeChanged += (sender, e) => UpdateExcludedScreen();
            VisibleChanged += (sender, e) => UpdateExcludedScreen();
            AddHideImagesButton();
        }

        /// <summary>Before the settings are written.</summary>
        private void StopImageDisplay()
        {
            if (m_ImageDisplay == null)
                return;
            m_ImageDisplay.CopyChoiceToSettings();
            m_ImageDisplay.Dispose();
            m_ImageDisplay = null;
        }

        private void UpdateExcludedScreen()
        {
            if (m_ImageDisplay != null)
                m_ImageDisplay.SetExcludedScreen(WindowScreen());
        }

        private String WindowScreen()
        {
            return ScreenSelection.WindowScreen(Visible, WindowState == FormWindowState.Minimized, Screen.FromControl(this).DeviceName);
        }

        /// <summary>Added in code, not in the designer, to keep the designer files untouched.</summary>
        private void AddHideImagesButton()
        {
            ToolStripButton button = new ToolStripButton(StringResources.HideAllImages, null, (sender, e) => HideAllImages());
            button.DisplayStyle = ToolStripItemDisplayStyle.Text;
            toolStrip1.Items.Insert(toolStrip1.Items.IndexOf(stopButton) + 1, button);
        }

        /// <summary>The settings page shows the current choice, also one made by a controller.</summary>
        private ISettingsDialogPage CreateImagesSettingsPage()
        {
            if (m_ImageDisplay != null)
                m_ImageDisplay.CopyChoiceToSettings();
            return new ImagesSettingsPage(Settings.Settings.Instance, ScreenCandidate.ReadAttached(), WindowScreen());
        }

        private void ApplyImagesSettings()
        {
            if (m_ImageDisplay != null)
                m_ImageDisplay.SetDisplay(Settings.Settings.Instance.ImageDisplayEnabled, Settings.Settings.Instance.ImageDisplayScreen);
        }

        #region IImageControlClient

        // a late network command may arrive after StopImageDisplay

        public ImageScreens GetImageScreens()
        {
            ImageDisplay display = m_ImageDisplay;
            return display != null ? display.GetScreens() : new ImageScreens(false, new List<ImageScreenInfo>());
        }

        public void SetImageDisplay(bool enabled, String deviceName)
        {
            ImageDisplay display = m_ImageDisplay;
            if (display == null)
                return;
            display.SetDisplay(enabled, deviceName);
            // a running Editor would otherwise write its older copy back on exit
            Settings.Settings.Instance.Commit();
        }

        public void HideAllImages()
        {
            Ares.Playing.PlayingModule.ProjectPlayer.HideAllImages();
        }

        #endregion

        // Both are called on the image screen thread. Network writes can block
        // (a slow controller, the command thread holding the connection lock),
        // so they run on the thread pool and never stall the image screen.

        private void ImageErrorOccurred(String message)
        {
            Messages.AddMessage(MessageType.Error, message);
            ThreadPool.QueueUserWorkItem(state =>
            {
                INetworks network = m_Network;
                if (network != null)
                {
                    network.ErrorOccurred(-1, message);
                }
            });
        }

        private void ImageScreensChanged()
        {
            ThreadPool.QueueUserWorkItem(state =>
            {
                INetworks network = m_Network;
                ImageDisplay display = m_ImageDisplay;
                if (network != null && display != null)
                {
                    // read when sent, so the last list sent is always the current one
                    network.InformClientOfImageScreens(display.GetScreens());
                }
            });
        }
    }
}
#endif
