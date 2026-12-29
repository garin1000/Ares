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
using System.Drawing;
using Ares.Playing;

namespace Ares.CommonGUI
{
    /// <summary>The window on the image screen, as the host uses it (UI thread).</summary>
    public interface IImageScreenWindow
    {
        ImageCompositionView View { get; }

        /// <summary>The attached screens.</summary>
        IList<ScreenCandidate> ReadScreens();

        /// <summary>Raised when screens were attached, removed or changed.</summary>
        event EventHandler ScreensChanged;

        /// <summary>Covers the screen with these bounds (pixels) without taking the focus.</summary>
        void ShowOn(Rectangle screenBounds);

        void HideWindow();

        /// <summary>Closes the window for good.</summary>
        void CloseWindow();
    }

    /// <summary>
    /// The image screen of a player: one window that covers the chosen screen
    /// and shows the composition. Created on the UI thread; all other public
    /// members can be called on any thread and never wait for the UI thread
    /// (requests are posted, the latest one wins). Errors on the UI thread
    /// are reported, the host stays usable.
    /// </summary>
    public sealed class ImageScreenHost : IImageDisplay, IDisposable
    {
        private readonly Action<String> m_ReportError;
        private readonly Func<Action, bool> m_PostToUi;
        private readonly IImageScreenWindow m_Window;
        private readonly ImageDisplayFanOut m_FanOut;

        private readonly object m_Lock = new object();
        // guarded by m_Lock
        private bool m_Disposed;
        private bool m_RequestedEnabled;
        private String m_RequestedScreenId;
        private String m_RequestedExcludedScreenId;
        private IList<ScreenCandidate> m_Screens;
        private String m_ShownScreen;

        /// <summary>UI thread; the window shows on the default dispatcher.</summary>
        public ImageScreenHost(Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError)
            : this(pullSnapshot, reportError, () => new ImageScreenWindow(), ImageDisplayFanOut.PostToDispatcher, ImageDisplayFanOut.LoadFile)
        {
        }

        /// <summary>UI thread.</summary>
        /// <param name="postToUi">runs the action later on the UI thread; false if it can't any more</param>
        public ImageScreenHost(Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError,
            Func<IImageScreenWindow> createWindow, Func<Action, bool> postToUi, LoadImage load)
        {
            m_ReportError = reportError;
            m_PostToUi = postToUi;
            m_Window = createWindow();
            m_Screens = m_Window.ReadScreens();
            m_Window.ScreensChanged += WindowScreensChanged;
            m_FanOut = new ImageDisplayFanOut(pullSnapshot, reportError, DecodeLimit, postToUi, load);
            m_FanOut.AddView(m_Window.View);
            // the window starts with the current composition, not with the next change
            m_FanOut.CompositionChanged();
        }

        /// <summary>Raised on the UI thread after the attached screens changed.</summary>
        public event EventHandler ScreensChanged;

        /// <summary>Id of the screen showing the images, or null.</summary>
        public String ShownScreen
        {
            get { lock (m_Lock) { return m_ShownScreen; } }
        }

        /// <summary>The attached screens, as last read on the UI thread.</summary>
        public IList<ScreenCandidate> GetScreens()
        {
            lock (m_Lock)
            {
                return new List<ScreenCandidate>(m_Screens);
            }
        }

        /// <summary>
        /// Shows the images on the configured screen, or hides them. The
        /// excluded screen (e.g. the one showing the player's window) is never used.
        /// </summary>
        public void Apply(bool enabled, String screenId, String excludedScreenId)
        {
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                m_RequestedEnabled = enabled;
                m_RequestedScreenId = screenId;
                m_RequestedExcludedScreenId = excludedScreenId;
            }
            PostGuarded(ShowOnChosenScreen);
        }

        public void CompositionChanged()
        {
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
            }
            m_FanOut.CompositionChanged();
        }

        /// <summary>Closes the window (later, on the UI thread); later calls are ignored.</summary>
        public void Dispose()
        {
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                m_Disposed = true;
            }
            TryPost(Guarded(Close));
        }

        private void Close()
        {
            m_Window.ScreensChanged -= WindowScreensChanged;
            m_FanOut.Dispose();
            m_Window.CloseWindow();
        }

        private void ShowOnChosenScreen()
        {
            bool enabled;
            String screenId;
            String excludedScreenId;
            IList<ScreenCandidate> screens;
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                enabled = m_RequestedEnabled;
                screenId = m_RequestedScreenId;
                excludedScreenId = m_RequestedExcludedScreenId;
                screens = m_Screens;
            }
            ScreenCandidate screen = ScreenSelection.Choose(screens, enabled, screenId, excludedScreenId);
            if (screen == null)
            {
                m_Window.HideWindow();
                SetShown(null);
                return;
            }
            // moving the window again would flicker and may take the focus
            if (screen.Id == ShownScreen)
                return;
            SetShown(null);
            m_Window.ShowOn(screen.Bounds);
            SetShown(screen.Id);
        }

        private void SetShown(String screenId)
        {
            lock (m_Lock)
            {
                m_ShownScreen = screenId;
            }
        }

        private void WindowScreensChanged(object sender, EventArgs e)
        {
            Guarded(() =>
            {
                IList<ScreenCandidate> screens = m_Window.ReadScreens();
                lock (m_Lock)
                {
                    if (m_Disposed)
                        return;
                    m_Screens = screens;
                }
                ShowOnChosenScreen();
                EventHandler screensChanged = ScreensChanged;
                if (screensChanged != null)
                    screensChanged(this, EventArgs.Empty);
            })();
        }

        /// <summary>UI thread (called by the fan-out).</summary>
        private Size DecodeLimit()
        {
            return ScreenSelection.DecodeLimit(GetScreens());
        }

        private void PostGuarded(Action action)
        {
            TryPost(Guarded(action));
        }

        /// <summary>Never throws: the callers are playback and network threads.</summary>
        private void TryPost(Action action)
        {
            try
            {
                m_PostToUi(action);
            }
            catch (Exception)
            {
                // the UI thread is gone (shutdown)
            }
        }

        private Action Guarded(Action action)
        {
            return () =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Report(ex);
                }
            };
        }

        private void Report(Exception ex)
        {
            try
            {
                m_ReportError(String.Format(StringResources.ImageDisplayError, ex.Message));
            }
            catch (Exception)
            {
                // reporting must never end the UI thread's work
            }
        }
    }
}
