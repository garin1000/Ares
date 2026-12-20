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
using Ares.CommonGUI;
using Ares.Players;

namespace Ares.CmdLinePlayer
{
    /// <summary>
    /// The image screen of the command-line player. The screen is chosen by the
    /// controller; the choice is kept here and stored in the player's settings.
    /// </summary>
    sealed class ImageDisplay : IDisposable
    {
        private readonly ImageScreenHost m_Host;
        private readonly object m_Lock = new object();
        // guarded by m_Lock
        private bool m_Enabled;
        private String m_DeviceName;

        /// <param name="reportError">called on the image screen thread</param>
        /// <param name="screensChanged">called on the image screen thread when the attached screens changed</param>
        public ImageDisplay(Action<String> reportError, Action screensChanged)
        {
            m_Enabled = Settings.Settings.Instance.ImageDisplayEnabled;
            m_DeviceName = Settings.Settings.Instance.ImageDisplayScreen;
            m_Host = new ImageScreenHost(Ares.Playing.PlayingModule.GetImageComposition, reportError);
            m_Host.ScreensChanged += (sender, e) => screensChanged();
            Ares.Playing.PlayingModule.SetImageDisplay(m_Host);
            m_Host.Apply(m_Enabled, m_DeviceName);
        }

        public ImageScreens GetScreens()
        {
            bool enabled;
            String deviceName;
            lock (m_Lock)
            {
                enabled = m_Enabled;
                deviceName = m_DeviceName;
            }
            IList<ScreenCandidate> candidates = m_Host.GetScreens();
            // the choice is shown even while the display is switched off
            ScreenCandidate selected = ScreenSelection.Choose(candidates, true, deviceName, null);
            List<ImageScreenInfo> screens = new List<ImageScreenInfo>();
            foreach (ScreenCandidate candidate in candidates)
            {
                screens.Add(new ImageScreenInfo(candidate.DeviceName, candidate.Bounds.Width, candidate.Bounds.Height,
                    candidate == selected, candidate.IsPrimary, ScreenSelection.IsSelectable(candidate, null)));
            }
            return new ImageScreens(enabled, screens);
        }

        public void SetDisplay(bool enabled, String deviceName)
        {
            lock (m_Lock)
            {
                m_Enabled = enabled;
                m_DeviceName = deviceName;
            }
            CopyChoiceToSettings();
            m_Host.Apply(enabled, deviceName);
        }

        /// <summary>Stores the choice in the settings (they may have been replaced meanwhile).</summary>
        public void CopyChoiceToSettings()
        {
            lock (m_Lock)
            {
                Settings.Settings.Instance.ImageDisplayEnabled = m_Enabled;
                Settings.Settings.Instance.ImageDisplayScreen = m_DeviceName;
            }
        }

        public void Dispose()
        {
            Ares.Playing.PlayingModule.SetImageDisplay(null);
            m_Host.Dispose();
        }
    }
}
#endif
