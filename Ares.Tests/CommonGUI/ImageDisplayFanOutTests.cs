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
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Ares.CommonGUI;
using Ares.Data;
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The fan-out between playback and the image views. The test thread is
    /// the UI thread: a hidden form provides the message queue, which the
    /// tests pump while they wait.
    /// </summary>
    [TestClass]
    public class ImageDisplayFanOutTests
    {
        private Form m_Form;
        private ImageCompositionView m_View;
        private ImageComposition m_Composition;
        private FakeLoader m_Loader;
        private List<string> m_Errors;
        private ImageDisplayFanOut m_FanOut;
        private int m_Pulls;

        [TestInitialize]
        public void SetUp()
        {
            m_Form = new Form();
            m_View = new ImageCompositionView();
            m_View.Size = new Size(200, 100);
            m_Form.Controls.Add(m_View);
            IntPtr handle = m_Form.Handle;
            m_Composition = new ImageComposition();
            m_Loader = new FakeLoader();
            m_Errors = new List<string>();
            m_Pulls = 0;
            m_FanOut = new ImageDisplayFanOut(m_Form, PullSnapshot, error => m_Errors.Add(error), m_Loader.Load);
            m_FanOut.AddView(m_View);
        }

        [TestCleanup]
        public void TearDown()
        {
            m_Loader.ReleaseAll();
            m_FanOut.Dispose();
            m_Form.Dispose();
        }

        [TestMethod]
        public void ShowsPulledComposition()
        {
            ShowBackground("a.jpg");

            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")), "view not updated");
            Assert.AreEqual(ImageFitMode.Fill, m_View.Background.FitMode);
            Assert.AreEqual(0, m_View.Overlays.Count);
        }

        [TestMethod]
        public void ShowsOverlays()
        {
            m_Composition.AddOverlay(new ImageItem("map.png", ImageFitMode.Fit, 60), this);
            m_FanOut.CompositionChanged();

            Assert.IsTrue(PumpUntil(() => m_View.Overlays.Count == 1), "overlay not shown");
            Assert.AreSame(m_Loader.BitmapFor("map.png"), m_View.Overlays[0].Bitmap);
            Assert.AreEqual(60, m_View.Overlays[0].MaximumSizePercent);
        }

        [TestMethod]
        public void KeepsOldBackgroundUntilNewDecoded()
        {
            ShowBackground("a.jpg");
            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));
            m_Loader.Hold("b.jpg");

            ShowBackground("b.jpg");
            Pump(200);

            Assert.IsTrue(ViewShows("a.jpg"), "old background must stay while the new one is decoded");
            Assert.IsFalse(IsDisposed(m_Loader.BitmapFor("a.jpg")));
            m_Loader.Release("b.jpg");
            Assert.IsTrue(PumpUntil(() => ViewShows("b.jpg")), "new background not shown");
        }

        [TestMethod]
        public void DisposesReplacedBitmaps()
        {
            ShowBackground("a.jpg");
            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));

            ShowBackground("b.jpg");
            Assert.IsTrue(PumpUntil(() => ViewShows("b.jpg")));

            Assert.IsTrue(IsDisposed(m_Loader.BitmapFor("a.jpg")), "replaced bitmap not disposed");
            Assert.IsFalse(IsDisposed(m_Loader.BitmapFor("b.jpg")));
        }

        [TestMethod]
        public void OvertakenDecode_Discarded()
        {
            m_Loader.Hold("a.jpg");
            ShowBackground("a.jpg");
            Pump(50);

            ShowBackground("b.jpg");
            Assert.IsTrue(PumpUntil(() => ViewShows("b.jpg")), "newer background not shown");
            m_Loader.Release("a.jpg");
            Assert.IsTrue(PumpUntil(() => m_Loader.BitmapFor("a.jpg") != null && IsDisposed(m_Loader.BitmapFor("a.jpg"))),
                "overtaken bitmap not disposed");

            Assert.IsTrue(ViewShows("b.jpg"), "overtaken decode must not replace the newer background");
        }

        [TestMethod]
        public void UnchangedImageNotReloaded()
        {
            ShowBackground("a.jpg");
            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));

            m_Composition.AddOverlay(new ImageItem("map.png", ImageFitMode.Fit, 60), this);
            m_FanOut.CompositionChanged();
            Assert.IsTrue(PumpUntil(() => m_View.Overlays.Count == 1));

            Assert.AreEqual(1, m_Loader.LoadCount("a.jpg"));
            Assert.IsTrue(ViewShows("a.jpg"));
        }

        [TestMethod]
        public void LoadError_ReportedAndBlack()
        {
            m_Loader.Fail("bad.jpg");

            ShowBackground("bad.jpg");

            Assert.IsTrue(PumpUntil(() => m_Errors.Count > 0), "error not reported");
            StringAssert.Contains(m_Errors[0], "bad.jpg");
            Assert.IsTrue(PumpUntil(() => m_View.Background != null));
            Assert.IsNull(m_View.Background.Bitmap);
        }

        [TestMethod]
        public void DecodesOffUiThread_CalledFromWorkerThread()
        {
            m_Composition.SetBackground(new ImageItem("a.jpg", ImageFitMode.Fill, 80), true, null);
            Thread worker = new Thread(() => m_FanOut.CompositionChanged());
            worker.Start();
            worker.Join();

            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")), "view not updated");
            Assert.AreNotEqual(Thread.CurrentThread.ManagedThreadId, m_Loader.LoadThreadId("a.jpg"));
        }

        [TestMethod]
        public void Dispose_DisposesBitmaps_LaterChangesIgnored()
        {
            ShowBackground("a.jpg");
            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));
            int pullsBefore = m_Pulls;

            m_FanOut.Dispose();
            ShowBackground("b.jpg");
            Pump(100);

            Assert.IsTrue(IsDisposed(m_Loader.BitmapFor("a.jpg")), "bitmap not disposed");
            Assert.AreEqual(pullsBefore, m_Pulls, "composition pulled after Dispose");
            Assert.IsNull(m_View.Background);
        }

        /// <summary>Guard: a decode that finishes after Dispose must not leak its bitmap.</summary>
        [TestMethod]
        public void Dispose_WhileDecoding_BitmapDisposed()
        {
            m_Loader.Hold("a.jpg");
            ShowBackground("a.jpg");
            Assert.IsTrue(PumpUntil(() => m_Loader.LoadCount("a.jpg") == 1), "decode not started");

            m_FanOut.Dispose();
            m_Loader.Release("a.jpg");

            Assert.IsTrue(PumpUntil(() => m_Loader.BitmapFor("a.jpg") != null && IsDisposed(m_Loader.BitmapFor("a.jpg"))),
                "bitmap of a decode finished after Dispose not disposed");
            Assert.IsNull(m_View.Background);
        }

        [TestMethod]
        public void ImageBeingDecoded_NotDecodedAgainForNewerComposition()
        {
            m_Loader.Hold("a.jpg");
            ShowBackground("a.jpg");
            Assert.IsTrue(PumpUntil(() => m_Loader.LoadCount("a.jpg") == 1), "decode not started");

            m_Composition.AddOverlay(new ImageItem("map.png", ImageFitMode.Fit, 60), this);
            m_FanOut.CompositionChanged();
            Pump(100);
            m_Loader.Release("a.jpg");

            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg") && m_View.Overlays.Count == 1), "latest composition not shown");
            Assert.AreEqual(1, m_Loader.LoadCount("a.jpg"), "background decoded twice");
            Assert.IsFalse(IsDisposed(m_Loader.BitmapFor("a.jpg")));
        }

        /// <summary>Guard (wiring; the rule itself is tested in ScreenSelectionTests).</summary>
        [TestMethod]
        public void DecodeLimit_FromAttachedScreens()
        {
            // the view may still be on another screen than the one it will show on
            m_View.Size = new Size(1, 1);

            ShowBackground("a.jpg");

            Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));
            Assert.AreEqual(ScreenSelection.DecodeLimit(ScreenCandidate.ReadAttached()), m_Loader.LastMaximumSize);
        }

        private ImageCompositionSnapshot PullSnapshot()
        {
            m_Pulls++;
            return m_Composition.GetSnapshot();
        }

        private void ShowBackground(string path)
        {
            m_Composition.SetBackground(new ImageItem(path, ImageFitMode.Fill, 80), true, null);
            m_FanOut.CompositionChanged();
        }

        private bool ViewShows(string path)
        {
            return m_View.Background != null && m_View.Background.Bitmap != null
                && ReferenceEquals(m_View.Background.Bitmap, m_Loader.BitmapFor(path));
        }

        private static bool PumpUntil(Func<bool> condition)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 3000)
            {
                Application.DoEvents();
                if (condition())
                    return true;
                Thread.Sleep(5);
            }
            return condition();
        }

        private static void Pump(int milliseconds)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < milliseconds)
            {
                Application.DoEvents();
                Thread.Sleep(5);
            }
        }

        private static bool IsDisposed(Bitmap bitmap)
        {
            try
            {
                int width = bitmap.Width;
                return false;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }

        /// <summary>
        /// Hands out one 10x10 bitmap per path, records loads and their thread,
        /// can hold a load back until released, and can fail.
        /// </summary>
        private class FakeLoader
        {
            private readonly object m_Lock = new object();
            private readonly Dictionary<string, Bitmap> m_Bitmaps = new Dictionary<string, Bitmap>();
            private readonly Dictionary<string, int> m_LoadCounts = new Dictionary<string, int>();
            private readonly Dictionary<string, int> m_LoadThreads = new Dictionary<string, int>();
            private readonly Dictionary<string, ManualResetEvent> m_Holds = new Dictionary<string, ManualResetEvent>();
            private readonly HashSet<string> m_Failing = new HashSet<string>();

            private Size m_LastMaximumSize;

            public Size LastMaximumSize
            {
                get { lock (m_Lock) { return m_LastMaximumSize; } }
            }

            public Bitmap Load(string filePath, Size maximumSize, out string errorMessage)
            {
                ManualResetEvent hold;
                lock (m_Lock)
                {
                    m_LastMaximumSize = maximumSize;
                    int count;
                    m_LoadCounts.TryGetValue(filePath, out count);
                    m_LoadCounts[filePath] = count + 1;
                    m_LoadThreads[filePath] = Thread.CurrentThread.ManagedThreadId;
                    m_Holds.TryGetValue(filePath, out hold);
                }
                if (hold != null)
                    hold.WaitOne(5000);
                lock (m_Lock)
                {
                    if (m_Failing.Contains(filePath))
                    {
                        errorMessage = "cannot read " + filePath;
                        return null;
                    }
                    errorMessage = null;
                    Bitmap bitmap = new Bitmap(10, 10);
                    m_Bitmaps[filePath] = bitmap;
                    return bitmap;
                }
            }

            public Bitmap BitmapFor(string filePath)
            {
                lock (m_Lock)
                {
                    Bitmap bitmap;
                    m_Bitmaps.TryGetValue(filePath, out bitmap);
                    return bitmap;
                }
            }

            public int LoadCount(string filePath)
            {
                lock (m_Lock)
                {
                    int count;
                    m_LoadCounts.TryGetValue(filePath, out count);
                    return count;
                }
            }

            public int LoadThreadId(string filePath)
            {
                lock (m_Lock)
                {
                    return m_LoadThreads[filePath];
                }
            }

            public void Hold(string filePath)
            {
                lock (m_Lock)
                {
                    m_Holds[filePath] = new ManualResetEvent(false);
                }
            }

            public void Release(string filePath)
            {
                lock (m_Lock)
                {
                    m_Holds[filePath].Set();
                }
            }

            public void ReleaseAll()
            {
                lock (m_Lock)
                {
                    foreach (ManualResetEvent hold in m_Holds.Values)
                        hold.Set();
                }
            }

            public void Fail(string filePath)
            {
                lock (m_Lock)
                {
                    m_Failing.Add(filePath);
                }
            }
        }
    }
}
