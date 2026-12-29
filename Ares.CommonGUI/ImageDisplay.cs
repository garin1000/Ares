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

namespace Ares.CommonGUI
{
    /// <summary>A screen as the player offers it for the images.</summary>
    public sealed class ImageScreenOption
    {
        public ImageScreenOption(String id, String name, int width, int height, bool isPrimary, bool isSelectable, bool isSelected)
        {
            Id = id;
            Name = name;
            Width = width;
            Height = height;
            IsPrimary = isPrimary;
            IsSelectable = isSelectable;
            IsSelected = isSelected;
        }

        public String Id { get; private set; }
        public String Name { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool IsPrimary { get; private set; }
        public bool IsSelectable { get; private set; }
        /// <summary>The chosen screen (also while the display is switched off).</summary>
        public bool IsSelected { get; private set; }
    }

    /// <summary>Whether the images are shown, and on which of the screens.</summary>
    public sealed class ImageScreenChoice
    {
        public ImageScreenChoice(bool enabled, String screenId, IList<ImageScreenOption> screens)
        {
            Enabled = enabled;
            ScreenId = screenId ?? String.Empty;
            Screens = screens;
        }

        public bool Enabled { get; private set; }
        /// <summary>Id of the chosen screen, also if it isn't attached now; empty for none.</summary>
        public String ScreenId { get; private set; }
        public IList<ImageScreenOption> Screens { get; private set; }
    }

    /// <summary>
    /// The image screen of the GUI Player. The screen is chosen in the
    /// player's settings or by a controller; the choice is kept here and
    /// stored in the settings. The screen showing the player's window is
    /// excluded. Created and disposed on the UI thread; the other members can
    /// be called on any thread.
    /// </summary>
    public sealed class ImageDisplay : IDisposable
    {
        private readonly ImageScreenHost m_Host;
        private readonly Action m_CommitSettings;
        private readonly object m_Lock = new object();
        // guarded by m_Lock
        private bool m_Enabled;
        private String m_ScreenId;
        private String m_ExcludedScreenId;
        private bool m_Disposed;

        /// <param name="reportError">called on the UI thread</param>
        /// <param name="screensChanged">called on the UI thread when the attached screens changed</param>
        public ImageDisplay(Action<String> reportError, Action screensChanged)
            : this(reportError, screensChanged, () => new ImageScreenWindow(), ImageDisplayFanOut.PostToDispatcher, ImageDisplayFanOut.LoadFile,
                  () => Settings.Settings.Instance.Commit())
        {
        }

        internal ImageDisplay(Action<String> reportError, Action screensChanged,
            Func<IImageScreenWindow> createWindow, Func<Action, bool> postToUi, LoadImage load, Action commitSettings)
        {
            m_CommitSettings = commitSettings;
            m_Enabled = Settings.Settings.Instance.ImageDisplayEnabled;
            m_ScreenId = Settings.Settings.Instance.ImageDisplayScreen;
            m_Host = new ImageScreenHost(Ares.Playing.PlayingModule.GetImageComposition, reportError, createWindow, postToUi, load);
            m_Host.ScreensChanged += (sender, e) => screensChanged();
            Ares.Playing.PlayingModule.SetImageDisplay(m_Host);
            ApplyChoice();
        }

        /// <summary>Id of the screen showing the images, or null.</summary>
        public String ShownScreen
        {
            get { return m_Host.ShownScreen; }
        }

        public ImageScreenChoice GetScreens()
        {
            bool enabled;
            String screenId;
            String excludedScreenId;
            lock (m_Lock)
            {
                enabled = m_Enabled;
                screenId = m_ScreenId;
                excludedScreenId = m_ExcludedScreenId;
            }
            IList<ScreenCandidate> candidates = m_Host.GetScreens();
            // the choice is shown even while the display is switched off
            ScreenCandidate selected = ScreenSelection.Choose(candidates, true, screenId, excludedScreenId);
            List<ImageScreenOption> screens = new List<ImageScreenOption>();
            foreach (ScreenCandidate candidate in candidates)
            {
                screens.Add(new ImageScreenOption(candidate.Id, candidate.Name, candidate.Bounds.Width, candidate.Bounds.Height,
                    candidate.IsPrimary, ScreenSelection.IsSelectable(candidate, excludedScreenId), candidate == selected));
            }
            return new ImageScreenChoice(enabled, screenId, screens);
        }

        /// <summary>
        /// Stores the choice in the settings and sends them to the Editor, so
        /// a running Editor doesn't write its older copy back.
        /// </summary>
        public void SetDisplay(bool enabled, String screenId)
        {
            lock (m_Lock)
            {
                m_Enabled = enabled;
                m_ScreenId = screenId;
            }
            CopyChoiceToSettings();
            m_CommitSettings();
            ApplyChoice();
        }

        /// <summary>Switches the images on or off on the chosen screen; stored like SetDisplay.</summary>
        public void SetEnabled(bool enabled)
        {
            lock (m_Lock)
            {
                m_Enabled = enabled;
            }
            CopyChoiceToSettings();
            m_CommitSettings();
            ApplyChoice();
        }

        /// <summary>
        /// The screen that must not show the images, e.g. the one with the
        /// player's window; null for none.
        /// </summary>
        /// <returns>whether it changed</returns>
        public bool SetExcludedScreen(String screenId)
        {
            lock (m_Lock)
            {
                if (m_ExcludedScreenId == screenId)
                    return false;
                m_ExcludedScreenId = screenId;
            }
            ApplyChoice();
            return true;
        }

        /// <summary>
        /// Stores the choice in the settings (they may have been replaced
        /// meanwhile): call it when the Editor's settings arrived and before
        /// the settings are written.
        /// </summary>
        /// <returns>whether the settings had another choice</returns>
        public bool CopyChoiceToSettings()
        {
            lock (m_Lock)
            {
                Settings.Settings settings = Settings.Settings.Instance;
                bool behind = settings.ImageDisplayEnabled != m_Enabled || settings.ImageDisplayScreen != (m_ScreenId ?? String.Empty);
                settings.ImageDisplayEnabled = m_Enabled;
                settings.ImageDisplayScreen = m_ScreenId;
                return behind;
            }
        }

        /// <summary>
        /// Under the lock, so an older choice never overtakes a newer one; the
        /// host only stores the request and posts it, it never calls back.
        /// </summary>
        private void ApplyChoice()
        {
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                m_Host.Apply(m_Enabled, m_ScreenId, m_ExcludedScreenId);
                // the user's choice, not whether the screen is attached right now:
                // an unplugged monitor shouldn't make sequences run past overlays
                Ares.Playing.PlayingModule.SetImagesShown(m_Enabled && !String.IsNullOrEmpty(m_ScreenId));
            }
        }

        public void Dispose()
        {
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                m_Disposed = true;
                Ares.Playing.PlayingModule.SetImageDisplay(null);
                Ares.Playing.PlayingModule.SetImagesShown(false);
            }
            m_Host.Dispose();
        }
    }
}
