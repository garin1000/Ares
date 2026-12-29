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
using Ares.CommonGUI;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// An image window that records what the host does with it, over fake
    /// screens that the test can change. UI thread (the view is a control).
    /// </summary>
    internal class FakeWindow : IImageScreenWindow
    {
        private IList<ScreenCandidate> m_Screens;
        private bool m_ThrowOnNextShow;

        public FakeWindow(IList<ScreenCandidate> screens)
        {
            m_Screens = screens;
            View = new ImageCompositionView();
            ReadThreadIds = new List<int>();
        }

        public ImageCompositionView View { get; private set; }
        public bool IsShown { get; private set; }
        public bool IsClosed { get; private set; }
        public Rectangle ShownBounds { get; private set; }
        public int ShowThreadId { get; private set; }
        public int ShowCount { get; private set; }
        public List<int> ReadThreadIds { get; private set; }

        public event EventHandler ScreensChanged;

        public IList<ScreenCandidate> ReadScreens()
        {
            ReadThreadIds.Add(Thread.CurrentThread.ManagedThreadId);
            return new List<ScreenCandidate>(m_Screens);
        }

        public void ShowOn(Rectangle screenBounds)
        {
            if (m_ThrowOnNextShow)
            {
                m_ThrowOnNextShow = false;
                throw new InvalidOperationException("show failed");
            }
            ShownBounds = screenBounds;
            ShowThreadId = Thread.CurrentThread.ManagedThreadId;
            ShowCount++;
            IsShown = true;
        }

        public void HideWindow()
        {
            IsShown = false;
        }

        public void CloseWindow()
        {
            IsShown = false;
            IsClosed = true;
        }

        public void ChangeScreens(IList<ScreenCandidate> screens)
        {
            m_Screens = screens;
            if (ScreensChanged != null)
                ScreensChanged(this, EventArgs.Empty);
        }

        public void ThrowOnNextShow()
        {
            m_ThrowOnNextShow = true;
        }
    }
}
