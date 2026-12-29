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
using Ares.Data;
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The host of the image window, with a fake window and fake screens. Each
    /// test runs on the UI thread of the headless app (the view is a control);
    /// posts to the UI thread go into a queue the test pumps.
    /// </summary>
    [TestClass]
    public class ImageScreenHostTests
    {
        private static readonly ScreenCandidate Primary = new ScreenCandidate("P", new Rectangle(0, 0, 1920, 1080), true);
        private static readonly ScreenCandidate Second = new ScreenCandidate("S", new Rectangle(1920, 0, 1280, 1024), false);
        private static readonly ScreenCandidate Third = new ScreenCandidate("T", new Rectangle(3200, 0, 3840, 2160), false);

        private UiQueue m_Ui;
        private FakeWindow m_Window;
        private ImageComposition m_Composition;
        private List<string> m_Errors;
        private int m_Pulls;
        private Size m_LastDecodeSize;
        private ImageScreenHost m_Host;

        private void SetUp()
        {
            m_Ui = new UiQueue();
            m_Window = new FakeWindow(new List<ScreenCandidate> { Primary, Second, Third });
            m_Composition = new ImageComposition();
            m_Errors = new List<string>();
            m_Pulls = 0;
            m_Host = new ImageScreenHost(PullSnapshot, error => m_Errors.Add(error), () => m_Window, m_Ui.Post, Load);
        }

        private void Run(Action test)
        {
            UiTest.Run(() =>
            {
                SetUp();
                try
                {
                    test();
                }
                finally
                {
                    m_Host.Dispose();
                    m_Ui.Pump();
                }
            });
        }

        [TestMethod]
        public void Apply_ConfiguredScreen_WindowCoversIt()
        {
            Run(() =>
            {
                m_Host.Apply(true, Second.Id, null);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown), "window not shown");
                Assert.AreEqual(Second.Bounds, m_Window.ShownBounds);
                Assert.AreEqual(Second.Id, m_Host.ShownScreen);
            });
        }

        [TestMethod]
        public void Apply_Disabled_Hidden()
        {
            Run(() =>
            {
                m_Host.Apply(true, Second.Id, null);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown));

                m_Host.Apply(false, Second.Id, null);

                Assert.IsTrue(m_Ui.PumpUntil(() => !m_Window.IsShown), "window not hidden");
                Assert.IsNull(m_Host.ShownScreen);
            });
        }

        [TestMethod]
        public void Apply_ConfiguredScreenExcluded_Hidden_LiftedShownAgain()
        {
            Run(() =>
            {
                m_Host.Apply(true, Second.Id, Second.Id);
                m_Ui.Pump();
                Assert.IsFalse(m_Window.IsShown, "shown on the excluded screen");

                m_Host.Apply(true, Second.Id, Third.Id);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown), "not shown after the exclusion was lifted");
                Assert.AreEqual(Second.Bounds, m_Window.ShownBounds);
            });
        }

        [TestMethod]
        public void Apply_FromWorkerThread_AppliedOnUiThread()
        {
            Run(() =>
            {
                Thread worker = new Thread(() => m_Host.Apply(true, Third.Id, null));
                worker.Start();
                worker.Join();
                Assert.IsFalse(m_Window.IsShown, "applied on the calling thread");

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown), "not applied");
                Assert.AreEqual(Thread.CurrentThread.ManagedThreadId, m_Window.ShowThreadId);
                Assert.AreEqual(Third.Bounds, m_Window.ShownBounds);
            });
        }

        [TestMethod]
        public void Start_PullsInitialComposition()
        {
            Run(() =>
            {
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Pulls > 0), "composition not pulled at the start");
            });
        }

        [TestMethod]
        public void CompositionChanged_Pulls()
        {
            Run(() =>
            {
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Pulls > 0));
                int pullsBefore = m_Pulls;

                m_Host.CompositionChanged();

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Pulls > pullsBefore), "composition not pulled after a change");
            });
        }

        [TestMethod]
        public void ShowsImagesInTheWindowsView()
        {
            Run(() =>
            {
                m_Composition.SetBackground(new ImageItem("a.jpg", ImageFitMode.Fit, 100), true, null);

                m_Host.CompositionChanged();

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.View.Background != null), "image not handed to the window's view");
                Assert.AreEqual(ImageFitMode.Fit, m_Window.View.Background.FitMode);
            });
        }

        [TestMethod]
        public void DecodeLimit_FromTheScreens()
        {
            Run(() =>
            {
                m_Composition.SetBackground(new ImageItem("a.jpg", ImageFitMode.Fit, 100), true, null);

                m_Host.CompositionChanged();

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.View.Background != null));
                Assert.AreEqual(Third.Bounds.Size, m_LastDecodeSize);
            });
        }

        [TestMethod]
        public void ScreenRemoved_Hidden_ScreensChangedRaised_BackShownAgain()
        {
            Run(() =>
            {
                int changes = 0;
                m_Host.ScreensChanged += (sender, e) => changes++;
                m_Host.Apply(true, Second.Id, null);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown));

                m_Window.ChangeScreens(new List<ScreenCandidate> { Primary, Third });

                Assert.IsTrue(m_Ui.PumpUntil(() => !m_Window.IsShown), "still shown on a removed screen");
                Assert.IsNull(m_Host.ShownScreen);
                Assert.AreEqual(2, m_Host.GetScreens().Count);
                Assert.AreEqual(1, changes, "ScreensChanged not raised");

                m_Window.ChangeScreens(new List<ScreenCandidate> { Primary, Second, Third });

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown), "not shown again when the screen came back");
                Assert.AreEqual(Second.Bounds, m_Window.ShownBounds);
            });
        }

        [TestMethod]
        public void GetScreens_FromWorkerThread()
        {
            Run(() =>
            {
                IList<ScreenCandidate> screens = null;
                Thread worker = new Thread(() => screens = m_Host.GetScreens());
                worker.Start();
                worker.Join();

                Assert.IsNotNull(screens);
                Assert.AreEqual(3, screens.Count);
                Assert.AreEqual(0, m_Window.ReadThreadIds.FindAll(id => id != Thread.CurrentThread.ManagedThreadId).Count,
                    "screens read on another thread than the UI thread");
            });
        }

        [TestMethod]
        public void Dispose_ClosesWindow_LaterCallsIgnored()
        {
            Run(() =>
            {
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Pulls > 0));
                int pullsBefore = m_Pulls;

                m_Host.Dispose();
                m_Host.Apply(true, Second.Id, null);
                m_Host.CompositionChanged();
                m_Ui.Pump();

                Assert.IsTrue(m_Window.IsClosed, "window not closed");
                Assert.IsFalse(m_Window.IsShown, "shown after Dispose");
                Assert.AreEqual(pullsBefore, m_Pulls, "composition pulled after Dispose");
            });
        }

        [TestMethod]
        public void ShowThrows_ReportedAndHostKeepsWorking()
        {
            Run(() =>
            {
                m_Window.ThrowOnNextShow();

                m_Host.Apply(true, Second.Id, null);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Errors.Count > 0), "error not reported");
                StringAssert.Contains(m_Errors[0], "show failed");
                m_Host.Apply(true, Third.Id, null);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown), "host doesn't work any more");
                Assert.AreEqual(Third.Bounds, m_Window.ShownBounds);
            });
        }

        [TestMethod]
        public void ShowThrows_NotShown_SameScreenTriedAgain()
        {
            Run(() =>
            {
                m_Host.Apply(true, Second.Id, null);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown));
                m_Window.ThrowOnNextShow();

                m_Host.Apply(true, Third.Id, null);

                Assert.IsTrue(m_Ui.PumpUntil(() => m_Errors.Count > 0), "error not reported");
                Assert.IsNull(m_Host.ShownScreen, "a screen reported as shown after showing failed");
                m_Host.Apply(true, Third.Id, null);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.ShownBounds == Third.Bounds), "same screen not tried again");
                Assert.AreEqual(Third.Id, m_Host.ShownScreen);
            });
        }

        /// <summary>Moving the window again flickers and may take the focus from the player.</summary>
        [TestMethod]
        public void Apply_SameScreenAgain_WindowNotMovedAgain()
        {
            Run(() =>
            {
                m_Host.Apply(true, Second.Id, null);
                Assert.IsTrue(m_Ui.PumpUntil(() => m_Window.IsShown));

                m_Host.Apply(true, Second.Id, Third.Id);
                m_Host.CompositionChanged();
                m_Ui.Pump();

                Assert.AreEqual(1, m_Window.ShowCount);
            });
        }

        /// <summary>Guard: playback and network threads call in; a failing post must not reach them.</summary>
        [TestMethod]
        public void PostThrows_NotPassedToTheCaller()
        {
            Run(() =>
            {
                m_Ui.ThrowOnPost();

                m_Host.Apply(true, Second.Id, null);
                m_Host.CompositionChanged();
            });
        }

        private ImageCompositionSnapshot PullSnapshot()
        {
            m_Pulls++;
            return m_Composition.GetSnapshot();
        }

        private AvaloniaBitmap Load(string filePath, Size maximumSize, out string errorMessage)
        {
            m_LastDecodeSize = maximumSize;
            errorMessage = null;
            return null;
        }

        private class FakeWindow : IImageScreenWindow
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
}
