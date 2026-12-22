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
using Ares.Playing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The image screen's own UI thread. The screens are faked; the second one
    /// lies far outside the desktop, so a shown window stays invisible.
    /// </summary>
    [TestClass]
    public class ImageScreenHostTests
    {
        private const string Primary = @"\\.\FAKE1";
        private const string Second = @"\\.\FAKE2";
        private static readonly Rectangle SecondBounds = new Rectangle(-20000, -20000, 320, 240);

        private readonly object m_Lock = new object();
        private ImageComposition m_Composition;
        private List<string> m_Errors;
        private List<Thread> m_PullThreads;
        private bool m_PullThrows;
        private bool m_ScreensThrow;
        private Thread m_FirstScreensThread;
        private ManualResetEvent m_ScreensGate;
        private Action m_OnPull;
        private ImageScreenHost m_Host;

        [TestInitialize]
        public void SetUp()
        {
            m_Composition = new ImageComposition();
            m_Errors = new List<string>();
            m_PullThreads = new List<Thread>();
            m_PullThrows = false;
            m_ScreensThrow = false;
            m_FirstScreensThread = null;
            m_OnPull = null;
            m_ScreensGate = new ManualResetEvent(true);
            m_Host = new ImageScreenHost(Pull, ReportError, FakeScreens);
        }

        [TestCleanup]
        public void TearDown()
        {
            m_ScreensGate.Set();
            m_Host.Dispose();
        }

        [TestMethod]
        public void Apply_BeforeHostStarted_StillApplied()
        {
            RestartHostWithStartHeld();

            m_Host.Apply(true, Second);
            m_ScreensGate.Set();

            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second), "request made during the start was lost");
        }

        [TestMethod]
        public void Dispose_BeforeHostStarted_ThreadEnds()
        {
            RestartHostWithStartHeld();
            Assert.IsTrue(WaitUntil(() => FirstScreensThread != null), "host thread not started");
            Thread host = FirstScreensThread;

            m_Host.Dispose();
            m_ScreensGate.Set();

            Assert.IsTrue(WaitUntil(() => !host.IsAlive), "host thread keeps running after an early Dispose");
        }

        [TestMethod]
        public void ClosedFromOutside_WindowStaysAndKeepsWorking()
        {
            m_Host.Apply(true, Second);
            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second), "not shown");
            Form form = FindImageForm();

            form.BeginInvoke((MethodInvoker)form.Close);
            Thread.Sleep(100);
            int pulls = PullCount;
            m_Host.CompositionChanged();

            Assert.IsTrue(WaitUntil(() => PullCount > pulls), "host no longer works after the window was closed");
            Assert.IsFalse(form.IsDisposed, "window closed");
            Assert.IsTrue(form.Visible);
        }

        /// <summary>Guard: no property set while showing and hiding recreates the window handle.</summary>
        [TestMethod]
        public void ShowHideShow_KeepsWorking()
        {
            m_Host.Apply(true, Second);
            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second));
            m_Host.Apply(false, Second);
            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == null));
            m_Host.Apply(true, Second);
            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second));
            int pulls = PullCount;

            m_Host.CompositionChanged();

            Assert.IsTrue(WaitUntil(() => PullCount > pulls), "change not pulled any more");
        }

        /// <summary>Guard: Dispose on the host thread itself must not wait for that thread.</summary>
        [TestMethod]
        public void Dispose_OnHostThread_ReturnsAndThreadEnds()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "never pulled");
            Thread host = PullThread(0);
            Stopwatch watch = Stopwatch.StartNew();
            lock (m_Lock)
                m_OnPull = () => m_Host.Dispose();

            m_Host.CompositionChanged();

            Assert.IsTrue(WaitUntil(() => !host.IsAlive), "host thread still running");
            Assert.IsTrue(watch.ElapsedMilliseconds < 1500, "Dispose on the host thread waited for itself");
        }

        /// <summary>Guard: an exception while applying is reported, the host stays usable.</summary>
        [TestMethod]
        public void ApplyThrows_ReportedAndHostKeepsRunning()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "host not started");
            lock (m_Lock)
                m_ScreensThrow = true;

            m_Host.Apply(true, Second);

            Assert.IsTrue(WaitUntil(() => ErrorCount > 0), "exception not reported");
            lock (m_Lock)
                m_ScreensThrow = false;
            m_Host.Apply(true, Second);
            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second), "host stopped after the exception");
        }

        [TestMethod]
        public void Start_PullsInitialComposition()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "initial composition not pulled");
        }

        [TestMethod]
        public void Thread_IsBackgroundSta()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "never pulled");
            Thread host = PullThread(0);

            Assert.AreNotSame(Thread.CurrentThread, host);
            Assert.IsTrue(host.IsBackground, "host thread must not keep the process alive");
            Assert.AreEqual(ApartmentState.STA, host.GetApartmentState());
        }

        [TestMethod]
        public void Start_Dispose_ThreadEndsWithinTimeout()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "never pulled");
            Thread host = PullThread(0);
            Stopwatch watch = Stopwatch.StartNew();

            m_Host.Dispose();

            Assert.IsFalse(host.IsAlive, "host thread still running after Dispose");
            Assert.IsTrue(watch.ElapsedMilliseconds < 3000, "Dispose took " + watch.ElapsedMilliseconds + " ms");
        }

        [TestMethod]
        public void CompositionChanged_FromWorkerThread_PullsOnHostThread()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "never pulled");
            Thread worker = new Thread(() => m_Host.CompositionChanged());

            worker.Start();
            worker.Join();

            Assert.IsTrue(WaitUntil(() => PullCount > 1), "change not pulled");
            Assert.AreSame(PullThread(0), PullThread(1));
            Assert.AreNotSame(worker, PullThread(1));
        }

        [TestMethod]
        public void Apply_ConfiguredScreen_WindowCoversIt()
        {
            m_Host.Apply(true, Second);

            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second), "not shown on the configured screen");
            Assert.AreEqual(SecondBounds, m_Host.ShownBounds);
        }

        [TestMethod]
        public void Apply_Disabled_NoVisibleForm()
        {
            m_Host.Apply(true, Second);
            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second), "not shown on the configured screen");

            m_Host.Apply(false, Second);

            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == null), "still shown after disabling");
            Assert.AreEqual(Rectangle.Empty, m_Host.ShownBounds);
            Assert.IsFalse(FindImageForm().Visible, "window still visible");
        }

        [TestMethod]
        public void Apply_ConfiguredScreenExcluded_NotShown()
        {
            m_Host.Apply(true, Second, null);
            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second), "not shown on the configured screen");

            m_Host.Apply(true, Second, Second);

            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == null), "still shown on the excluded screen");
        }

        [TestMethod]
        public void Apply_ExclusionLifted_ShownAgain() // (G)
        {
            m_Host.Apply(true, Second, Second);
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "host not started");

            m_Host.Apply(true, Second, Primary);

            Assert.IsTrue(WaitUntil(() => m_Host.ShownScreen == Second), "not shown after the exclusion moved away");
        }

        /// <summary>Guard: passed already when Dispose only set the flag.</summary>
        [TestMethod]
        public void ApplyAfterDispose_NoOp()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "never pulled");
            int pulls = PullCount;
            m_Host.Dispose();

            m_Host.Apply(true, Second);
            m_Host.CompositionChanged();
            Thread.Sleep(100);

            Assert.IsNull(m_Host.ShownScreen);
            Assert.AreEqual(pulls, PullCount);
        }

        [TestMethod]
        public void HostThreadException_ReportedThroughCallback_ThreadKeepsRunning()
        {
            Assert.IsTrue(WaitUntil(() => PullCount > 0), "never pulled");
            lock (m_Lock)
                m_PullThrows = true;

            m_Host.CompositionChanged();

            Assert.IsTrue(WaitUntil(() => ErrorCount > 0), "exception not reported");
            lock (m_Lock)
            {
                StringAssert.Contains(m_Errors[0], "pull failed");
                m_PullThrows = false;
            }
            int pulls = PullCount;
            m_Host.CompositionChanged();
            Assert.IsTrue(WaitUntil(() => PullCount > pulls), "host thread stopped after the exception");
        }

        [TestMethod]
        public void GetScreens_ReturnsScreensFromAnyThread()
        {
            IList<ScreenCandidate> screens = m_Host.GetScreens();

            Assert.AreEqual(2, screens.Count);
            Assert.AreEqual(Second, screens[1].DeviceName);
        }

        private ImageCompositionSnapshot Pull()
        {
            Action onPull;
            lock (m_Lock)
            {
                m_PullThreads.Add(Thread.CurrentThread);
                if (m_PullThrows)
                    throw new InvalidOperationException("pull failed");
                onPull = m_OnPull;
            }
            if (onPull != null)
                onPull();
            return m_Composition.GetSnapshot();
        }

        /// <summary>The new host's thread blocks in its first screen query until the gate is set.</summary>
        private void RestartHostWithStartHeld()
        {
            m_Host.Dispose();
            lock (m_Lock)
                m_FirstScreensThread = null;
            m_ScreensGate.Reset();
            m_Host = new ImageScreenHost(Pull, ReportError, FakeScreens);
        }

        private Thread FirstScreensThread
        {
            get { lock (m_Lock) return m_FirstScreensThread; }
        }

        /// <summary>The image window of the current host (the others are disposed).</summary>
        private static Form FindImageForm()
        {
            foreach (Form form in Application.OpenForms)
            {
                if (form.GetType().Name == "ImageScreenForm" && !form.IsDisposed)
                    return form;
            }
            Assert.Fail("image window not found");
            return null;
        }

        private void ReportError(string error)
        {
            lock (m_Lock)
                m_Errors.Add(error);
        }

        private IList<ScreenCandidate> FakeScreens()
        {
            lock (m_Lock)
            {
                if (m_FirstScreensThread == null)
                    m_FirstScreensThread = Thread.CurrentThread;
            }
            m_ScreensGate.WaitOne(10000);
            lock (m_Lock)
            {
                if (m_ScreensThrow)
                    throw new InvalidOperationException("screens failed");
            }
            return new List<ScreenCandidate>
            {
                new ScreenCandidate(Primary, new Rectangle(0, 0, 800, 600), true),
                new ScreenCandidate(Second, SecondBounds, false),
            };
        }

        private int PullCount
        {
            get { lock (m_Lock) return m_PullThreads.Count; }
        }

        private int ErrorCount
        {
            get { lock (m_Lock) return m_Errors.Count; }
        }

        private Thread PullThread(int index)
        {
            lock (m_Lock)
                return m_PullThreads[index];
        }

        private static bool WaitUntil(Func<bool> condition)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 3000)
            {
                if (condition())
                    return true;
                Thread.Sleep(5);
            }
            return condition();
        }
    }
}
