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
using System.Threading;
using System.Windows.Forms;
using Ares.Playing;

namespace Ares.CommonGUI
{
    /// <summary>
    /// The image screen of a player: a window on its own UI thread (STA,
    /// background), so players without a message loop can show images too.
    /// One host per process. All public members can be called on any thread
    /// and never wait for the host thread, except Dispose (until the thread
    /// ended, with a timeout). Requests made while the window is still being
    /// created are applied once it exists.
    /// </summary>
    public sealed class ImageScreenHost : IImageDisplay, IDisposable
    {
        private const int StopTimeoutMs = 2000;
        private const int DisplayChangeDelayMs = 500;

        private readonly Func<ImageCompositionSnapshot> m_PullSnapshot;
        private readonly Action<String> m_ReportError;
        private readonly Func<IList<ScreenCandidate>> m_GetScreens;
        private readonly Thread m_Thread;
        private readonly ApplicationContext m_Context = new ApplicationContext();

        private readonly object m_Lock = new object();
        // guarded by m_Lock
        private bool m_Disposed;
        private ImageScreenForm m_Form;
        private ImageDisplayFanOut m_FanOut;
        private bool m_RequestedEnabled;
        private String m_RequestedDeviceName;
        private String m_RequestedExcludedDeviceName;

        private readonly object m_ShownLock = new object();
        private String m_ShownScreen;
        private Rectangle m_ShownBounds;

        // used on the host thread only
        private bool m_Enabled;
        private String m_DeviceName;
        private String m_ExcludedDeviceName;
        private System.Windows.Forms.Timer m_DisplayChangeTimer;

        public ImageScreenHost(Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError)
            : this(pullSnapshot, reportError, ScreenCandidate.ReadAttached)
        {
        }

        public ImageScreenHost(Func<ImageCompositionSnapshot> pullSnapshot, Action<String> reportError, Func<IList<ScreenCandidate>> getScreens)
        {
            m_PullSnapshot = pullSnapshot;
            m_ReportError = reportError;
            m_GetScreens = getScreens;
            m_Thread = new Thread(Run);
            m_Thread.Name = "Ares image screen";
            m_Thread.IsBackground = true;
            m_Thread.SetApartmentState(ApartmentState.STA);
            m_Thread.Start();
        }

        /// <summary>Raised on the host thread after the attached screens changed.</summary>
        public event EventHandler ScreensChanged;

        /// <summary>Device name of the screen showing the images, or null.</summary>
        public String ShownScreen
        {
            get { lock (m_ShownLock) { return m_ShownScreen; } }
        }

        /// <summary>Bounds of the image window, or empty if it isn't shown.</summary>
        public Rectangle ShownBounds
        {
            get { lock (m_ShownLock) { return m_ShownBounds; } }
        }

        public IList<ScreenCandidate> GetScreens()
        {
            return m_GetScreens();
        }

        /// <summary>Shows the images on the configured screen, or hides them.</summary>
        public void Apply(bool enabled, String deviceName)
        {
            Apply(enabled, deviceName, null);
        }

        /// <summary>
        /// Shows the images on the configured screen, or hides them. The
        /// excluded screen (e.g. the one showing the player's window) is never used.
        /// </summary>
        public void Apply(bool enabled, String deviceName, String excludedDeviceName)
        {
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                m_RequestedEnabled = enabled;
                m_RequestedDeviceName = deviceName;
                m_RequestedExcludedDeviceName = excludedDeviceName;
            }
            PostToHost(ApplyLatestRequest);
        }

        public void CompositionChanged()
        {
            ImageDisplayFanOut fanOut;
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                fanOut = m_FanOut;
            }
            // before the start, the host pulls the composition itself
            if (fanOut != null)
                fanOut.CompositionChanged();
        }

        /// <summary>Closes the window and ends the host thread; later calls are ignored.</summary>
        public void Dispose()
        {
            ImageScreenForm form;
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                m_Disposed = true;
                form = m_Form;
            }
            // without a window yet, the host thread sees m_Disposed and ends by itself
            if (form != null)
                PostTo(form, m_Context.ExitThread);
            if (Thread.CurrentThread != m_Thread)
                m_Thread.Join(StopTimeoutMs);
        }

        private void Run()
        {
            ImageScreenForm form = null;
            ImageDisplayFanOut fanOut = null;
            try
            {
                // catch exceptions on this thread also with a debugger attached
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException, true);
                Application.ThreadException += (sender, e) => Report(e.Exception);
                // the first use of Screen on a thread with a message loop, so the
                // screens cache learns of display changes (see FormDisplayChanged)
                m_GetScreens();
                m_DisplayChangeTimer = new System.Windows.Forms.Timer();
                m_DisplayChangeTimer.Interval = DisplayChangeDelayMs;
                m_DisplayChangeTimer.Tick += DisplayChangeTimerTick;
                form = new ImageScreenForm();
                form.DisplayChanged += FormDisplayChanged;
                IntPtr handle = form.Handle;
                fanOut = new ImageDisplayFanOut(form, m_PullSnapshot, m_ReportError);
                fanOut.AddView(form.View);
                lock (m_Lock)
                {
                    if (m_Disposed)
                        return;
                    m_Form = form;
                    m_FanOut = fanOut;
                }
                fanOut.CompositionChanged();
                ApplyLatestRequest();
                Application.Run(m_Context);
            }
            catch (Exception ex)
            {
                Report(ex);
            }
            finally
            {
                CloseOnHost(form, fanOut);
            }
        }

        private void CloseOnHost(ImageScreenForm form, ImageDisplayFanOut fanOut)
        {
            try
            {
                if (fanOut != null)
                    fanOut.Dispose();
                if (form != null)
                    form.Dispose();
                if (m_DisplayChangeTimer != null)
                    m_DisplayChangeTimer.Dispose();
            }
            catch (Exception ex)
            {
                Report(ex);
            }
        }

        private void PostToHost(MethodInvoker action)
        {
            ImageScreenForm form;
            lock (m_Lock)
            {
                if (m_Disposed)
                    return;
                form = m_Form;
            }
            // without a window yet, Run applies the latest request itself
            if (form != null)
                PostTo(form, action);
        }

        private static void PostTo(ImageScreenForm form, MethodInvoker action)
        {
            try
            {
                if (form.IsHandleCreated)
                    form.BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
                // the window is gone meanwhile; the thread ends anyway
            }
        }

        private void ApplyLatestRequest()
        {
            lock (m_Lock)
            {
                m_Enabled = m_RequestedEnabled;
                m_DeviceName = m_RequestedDeviceName;
                m_ExcludedDeviceName = m_RequestedExcludedDeviceName;
            }
            ShowOnChosenScreen();
        }

        private void ShowOnChosenScreen()
        {
            ScreenCandidate screen = ScreenSelection.Choose(m_GetScreens(), m_Enabled, m_DeviceName, m_ExcludedDeviceName);
            if (screen == null)
            {
                m_Form.Hide();
                SetShown(null, Rectangle.Empty);
                return;
            }
            m_Form.Bounds = screen.Bounds;
            if (!m_Form.Visible)
                m_Form.Show();
            SetShown(screen.DeviceName, m_Form.Bounds);
        }

        private void SetShown(String deviceName, Rectangle bounds)
        {
            lock (m_ShownLock)
            {
                m_ShownScreen = deviceName;
                m_ShownBounds = bounds;
            }
        }

        private void FormDisplayChanged(object sender, EventArgs e)
        {
            // Screen caches the screens until it hears of the change itself; wait for that
            m_DisplayChangeTimer.Stop();
            m_DisplayChangeTimer.Start();
        }

        private void DisplayChangeTimerTick(object sender, EventArgs e)
        {
            m_DisplayChangeTimer.Stop();
            ShowOnChosenScreen();
            if (ScreensChanged != null)
                ScreensChanged(this, EventArgs.Empty);
        }

        private void Report(Exception ex)
        {
            try
            {
                m_ReportError(String.Format(StringResources.ImageDisplayError, ex.Message));
            }
            catch (Exception)
            {
                // reporting must never end the host thread
            }
        }
    }
}
