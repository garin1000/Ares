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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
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
    /// The fan-out between playback and the image views. Each test runs on the
    /// UI thread of the headless app (views and bitmaps need it); posts to the
    /// UI thread go into a queue that the test pumps while it waits. Decoding
    /// runs on real worker threads.
    /// </summary>
    [TestClass]
    public class ImageDisplayFanOutTests
    {
        private static readonly Size Limit = new Size(1920, 1080);

        private ImageCompositionView m_View;
        private ImageComposition m_Composition;
        private FakeLoader m_Loader;
        private List<string> m_Errors;
        private UiQueue m_Ui;
        private ImageDisplayFanOut m_FanOut;
        private int m_Pulls;

        private void SetUp()
        {
            m_View = new ImageCompositionView();
            m_Composition = new ImageComposition();
            m_Loader = new FakeLoader();
            m_Errors = new List<string>();
            m_Ui = new UiQueue();
            m_Pulls = 0;
            m_FanOut = new ImageDisplayFanOut(PullSnapshot, error => m_Errors.Add(error), () => Limit, m_Ui.Post, m_Loader.Load);
            m_FanOut.AddView(m_View);
        }

        private void TearDown()
        {
            m_Loader.ReleaseAll();
            m_FanOut.Dispose();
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
                    TearDown();
                }
            });
        }

        [TestMethod]
        public void IsDisposedHelper_TellsDisposedBitmaps()
        {
            UiTest.Run(() =>
            {
                AvaloniaBitmap bitmap = FakeLoader.NewBitmap();
                Assert.IsFalse(IsDisposed(bitmap));
                bitmap.Dispose();
                Assert.IsTrue(IsDisposed(bitmap));
            });
        }

        [TestMethod]
        public void ShowsPulledComposition()
        {
            Run(() =>
            {
                ShowBackground("a.jpg");

                Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")), "view not updated");
                Assert.AreEqual(ImageFitMode.Fill, m_View.Background.FitMode);
                Assert.AreEqual(0, m_View.Overlays.Count);
            });
        }

        [TestMethod]
        public void ShowsOverlays()
        {
            Run(() =>
            {
                m_Composition.AddOverlay(new ImageItem("map.png", ImageFitMode.Fit, 60), this);
                m_FanOut.CompositionChanged();

                Assert.IsTrue(PumpUntil(() => m_View.Overlays.Count == 1), "overlay not shown");
                Assert.AreSame(m_Loader.BitmapFor("map.png"), m_View.Overlays[0].Bitmap);
                Assert.AreEqual(60, m_View.Overlays[0].MaximumSizePercent);
            });
        }

        [TestMethod]
        public void KeepsOldBackgroundUntilNewDecoded()
        {
            Run(() =>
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
            });
        }

        [TestMethod]
        public void DisposesReplacedBitmaps()
        {
            Run(() =>
            {
                ShowBackground("a.jpg");
                Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));

                ShowBackground("b.jpg");
                Assert.IsTrue(PumpUntil(() => ViewShows("b.jpg")));

                Assert.IsTrue(IsDisposed(m_Loader.BitmapFor("a.jpg")), "replaced bitmap not disposed");
                Assert.IsFalse(IsDisposed(m_Loader.BitmapFor("b.jpg")));
            });
        }

        [TestMethod]
        public void OvertakenDecode_Discarded()
        {
            Run(() =>
            {
                m_Loader.Hold("a.jpg");
                ShowBackground("a.jpg");
                Pump(50);

                ShowBackground("b.jpg");
                Pump(50);
                // b is decoded after a (one decode at a time)
                m_Loader.Release("a.jpg");
                Assert.IsTrue(PumpUntil(() => ViewShows("b.jpg")), "newer background not shown");
                Assert.IsTrue(PumpUntil(() => m_Loader.BitmapFor("a.jpg") != null && IsDisposed(m_Loader.BitmapFor("a.jpg"))),
                    "overtaken bitmap not disposed");

                Pump(100);
                Assert.IsTrue(ViewShows("b.jpg"), "overtaken decode must not replace the newer background");
            });
        }

        [TestMethod]
        public void UnchangedImageNotReloaded()
        {
            Run(() =>
            {
                ShowBackground("a.jpg");
                Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));

                m_Composition.AddOverlay(new ImageItem("map.png", ImageFitMode.Fit, 60), this);
                m_FanOut.CompositionChanged();
                Assert.IsTrue(PumpUntil(() => m_View.Overlays.Count == 1));

                Assert.AreEqual(1, m_Loader.LoadCount("a.jpg"));
                Assert.IsTrue(ViewShows("a.jpg"));
            });
        }

        [TestMethod]
        public void LoadError_ReportedAndBlack()
        {
            Run(() =>
            {
                m_Loader.Fail("bad.jpg");

                ShowBackground("bad.jpg");

                Assert.IsTrue(PumpUntil(() => m_Errors.Count > 0), "error not reported");
                StringAssert.Contains(m_Errors[0], "bad.jpg");
                Assert.IsTrue(PumpUntil(() => m_View.Background != null));
                Assert.IsNull(m_View.Background.Bitmap);
            });
        }

        [TestMethod]
        public void LoaderThrows_ReportedAndBlack()
        {
            Run(() =>
            {
                m_Loader.Throw("broken.jpg");

                ShowBackground("broken.jpg");

                Assert.IsTrue(PumpUntil(() => m_Errors.Count > 0), "error not reported");
                StringAssert.Contains(m_Errors[0], "broken.jpg");
                Assert.IsTrue(PumpUntil(() => m_View.Background != null));
                Assert.IsNull(m_View.Background.Bitmap);
            });
        }

        [TestMethod]
        public void DecodesOffUiThread_CalledFromWorkerThread()
        {
            Run(() =>
            {
                m_Composition.SetBackground(new ImageItem("a.jpg", ImageFitMode.Fill, 80), true, null);
                Thread worker = new Thread(() => m_FanOut.CompositionChanged());
                worker.Start();
                worker.Join();

                Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")), "view not updated");
                Assert.AreNotEqual(Thread.CurrentThread.ManagedThreadId, m_Loader.LoadThreadId("a.jpg"));
            });
        }

        [TestMethod]
        public void Dispose_DisposesBitmaps_LaterChangesIgnored()
        {
            Run(() =>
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
            });
        }

        /// <summary>Guard: a decode that finishes after Dispose must not leak its bitmap.</summary>
        [TestMethod]
        public void Dispose_WhileDecoding_BitmapDisposed()
        {
            Run(() =>
            {
                m_Loader.Hold("a.jpg");
                ShowBackground("a.jpg");
                Assert.IsTrue(PumpUntil(() => m_Loader.LoadCount("a.jpg") == 1), "decode not started");

                m_FanOut.Dispose();
                m_Loader.Release("a.jpg");

                Assert.IsTrue(PumpUntil(() => m_Loader.BitmapFor("a.jpg") != null && IsDisposed(m_Loader.BitmapFor("a.jpg"))),
                    "bitmap of a decode finished after Dispose not disposed");
                Assert.IsNull(m_View.Background);
            });
        }

        /// <summary>Guard: a decode that finishes when the UI thread takes no more posts must not leak its bitmap.</summary>
        [TestMethod]
        public void UiGoneWhileDecoding_BitmapDisposed()
        {
            Run(() =>
            {
                m_Loader.Hold("a.jpg");
                ShowBackground("a.jpg");
                Assert.IsTrue(PumpUntil(() => m_Loader.LoadCount("a.jpg") == 1), "decode not started");

                m_Ui.Close();
                m_Loader.Release("a.jpg");

                Assert.IsTrue(PumpUntil(() => m_Loader.BitmapFor("a.jpg") != null && IsDisposed(m_Loader.BitmapFor("a.jpg"))),
                    "bitmap of a decode the UI thread can't take any more not disposed");
            });
        }

        /// <summary>Quick switching through big images must not decode them all at once.</summary>
        [TestMethod]
        public void OneDecodeAtATime_NewerWaitsForTheRunningOne()
        {
            Run(() =>
            {
                m_Loader.Hold("a.jpg");
                ShowBackground("a.jpg");
                Assert.IsTrue(PumpUntil(() => m_Loader.LoadCount("a.jpg") == 1), "decode not started");

                ShowBackground("b.jpg");
                ShowBackground("c.jpg");
                Pump(200);

                Assert.AreEqual(0, m_Loader.LoadCount("b.jpg") + m_Loader.LoadCount("c.jpg"), "decoded while another decode runs");
                m_Loader.Release("a.jpg");
                Assert.IsTrue(PumpUntil(() => ViewShows("c.jpg")), "latest background not shown");
                Assert.AreEqual(0, m_Loader.LoadCount("b.jpg"), "overtaken composition decoded");
            });
        }

        /// <summary>Guard: an exception when posting the result must not end the program (worker thread).</summary>
        [TestMethod]
        public void PostThrowsAfterDecoding_BitmapDisposed()
        {
            Run(() =>
            {
                m_Loader.Hold("a.jpg");
                ShowBackground("a.jpg");
                Assert.IsTrue(PumpUntil(() => m_Loader.LoadCount("a.jpg") == 1), "decode not started");

                m_Ui.ThrowOnPost();
                m_Loader.Release("a.jpg");

                Assert.IsTrue(PumpUntil(() => m_Loader.BitmapFor("a.jpg") != null && IsDisposed(m_Loader.BitmapFor("a.jpg"))),
                    "bitmap not disposed when posting failed");
            });
        }

        /// <summary>Guard: playback threads call CompositionChanged; a failing post must not reach them.</summary>
        [TestMethod]
        public void PostThrowsOnChange_NotPassedToTheCaller()
        {
            Run(() =>
            {
                m_Ui.ThrowOnPost();

                m_FanOut.CompositionChanged();
            });
        }

        [TestMethod]
        public void ImageBeingDecoded_NotDecodedAgainForNewerComposition()
        {
            Run(() =>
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
            });
        }

        [TestMethod]
        public void DecodeLimit_FromTheGivenFunction()
        {
            Run(() =>
            {
                ShowBackground("a.jpg");

                Assert.IsTrue(PumpUntil(() => ViewShows("a.jpg")));
                Assert.AreEqual(Limit, m_Loader.LastMaximumSize);
            });
        }

        [TestMethod]
        public void LoadFile_AvaloniaBitmapOfTheImage()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ares-fanout-" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                using (SkiaSharp.SKBitmap image = new SkiaSharp.SKBitmap(6, 3))
                {
                    image.Erase(SkiaSharp.SKColors.Blue);
                    using (SkiaSharp.SKData png = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100))
                        System.IO.File.WriteAllBytes(path, png.ToArray());
                }
                UiTest.Run(() =>
                {
                    string error;
                    using (AvaloniaBitmap loaded = ImageDisplayFanOut.LoadFile(path, new Size(100, 100), out error))
                    {
                        Assert.IsNull(error);
                        Assert.IsNotNull(loaded, "no bitmap");
                        Assert.AreEqual(new Avalonia.PixelSize(6, 3), loaded.PixelSize);
                    }
                });
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        }

        [TestMethod]
        public void LoadFile_MissingFile_NullAndMessage()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ares-fanout-missing-" + Guid.NewGuid().ToString("N") + ".png");
            UiTest.Run(() =>
            {
                string error;
                AvaloniaBitmap loaded = ImageDisplayFanOut.LoadFile(path, new Size(100, 100), out error);

                Assert.IsNull(loaded);
                StringAssert.Contains(error, path);
            });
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

        private bool PumpUntil(Func<bool> condition)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 3000)
            {
                m_Ui.Pump();
                if (condition())
                    return true;
                Thread.Sleep(5);
            }
            return condition();
        }

        private void Pump(int milliseconds)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < milliseconds)
            {
                m_Ui.Pump();
                Thread.Sleep(5);
            }
        }

        private static bool IsDisposed(AvaloniaBitmap bitmap)
        {
            // the fake's bitmaps are writeable; locking reaches the platform bitmap, which is gone after Dispose
            try
            {
                using (((Avalonia.Media.Imaging.WriteableBitmap)bitmap).Lock())
                {
                }
                return false;
            }
            catch (ObjectDisposedException)
            {
                return true;
            }
        }

        /// <summary>Stands for the UI thread's dispatcher: posts wait until the test pumps.</summary>
        private class UiQueue
        {
            private readonly ConcurrentQueue<Action> m_Actions = new ConcurrentQueue<Action>();
            private volatile bool m_Closed;
            private volatile bool m_Throwing;

            public bool Post(Action action)
            {
                if (m_Throwing)
                    throw new InvalidOperationException("dispatcher shut down");
                if (m_Closed)
                    return false;
                m_Actions.Enqueue(action);
                return true;
            }

            public void Pump()
            {
                Action action;
                while (m_Actions.TryDequeue(out action))
                    action();
            }

            public void Close()
            {
                m_Closed = true;
            }

            public void ThrowOnPost()
            {
                m_Throwing = true;
            }
        }

        /// <summary>
        /// Hands out one 10x10 bitmap per path, records loads and their thread,
        /// can hold a load back until released, and can fail or throw.
        /// </summary>
        private class FakeLoader
        {
            private readonly object m_Lock = new object();
            private readonly Dictionary<string, AvaloniaBitmap> m_Bitmaps = new Dictionary<string, AvaloniaBitmap>();
            private readonly Dictionary<string, int> m_LoadCounts = new Dictionary<string, int>();
            private readonly Dictionary<string, int> m_LoadThreads = new Dictionary<string, int>();
            private readonly Dictionary<string, ManualResetEvent> m_Holds = new Dictionary<string, ManualResetEvent>();
            private readonly HashSet<string> m_Failing = new HashSet<string>();
            private readonly HashSet<string> m_Throwing = new HashSet<string>();

            private Size m_LastMaximumSize;

            public static AvaloniaBitmap NewBitmap()
            {
                return new Avalonia.Media.Imaging.WriteableBitmap(new Avalonia.PixelSize(10, 10), new Avalonia.Vector(96, 96),
                    Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul);
            }

            public Size LastMaximumSize
            {
                get { lock (m_Lock) { return m_LastMaximumSize; } }
            }

            public AvaloniaBitmap Load(string filePath, Size maximumSize, out string errorMessage)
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
                    if (m_Throwing.Contains(filePath))
                        throw new InvalidOperationException("exploded: " + filePath);
                    if (m_Failing.Contains(filePath))
                    {
                        errorMessage = "cannot read " + filePath;
                        return null;
                    }
                    errorMessage = null;
                    AvaloniaBitmap bitmap = NewBitmap();
                    m_Bitmaps[filePath] = bitmap;
                    return bitmap;
                }
            }

            public AvaloniaBitmap BitmapFor(string filePath)
            {
                lock (m_Lock)
                {
                    AvaloniaBitmap bitmap;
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

            public void Throw(string filePath)
            {
                lock (m_Lock)
                {
                    m_Throwing.Add(filePath);
                }
            }
        }
    }
}
