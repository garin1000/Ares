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
using System.Threading;
using Ares.Playing;

namespace Ares.Tests.Playing
{
    /// <summary>Counts composition changes; can throw to test error handling.</summary>
    internal class FakeDisplay : IImageDisplay
    {
        private int m_ChangeCount;

        public bool ThrowOnChange { get; set; }

        public int ChangeCount { get { return Interlocked.CompareExchange(ref m_ChangeCount, 0, 0); } }

        public void CompositionChanged()
        {
            Interlocked.Increment(ref m_ChangeCount);
            if (ThrowOnChange)
                throw new InvalidOperationException("display broken");
        }
    }

    /// <summary>Records finished elements and errors of the element player.</summary>
    internal class RecordingCallbacks : IElementPlayingCallbacks
    {
        private readonly object m_Lock = new object();
        private readonly Dictionary<int, int> m_FinishCounts = new Dictionary<int, int>();

        public List<string> Errors { get; private set; }

        public RecordingCallbacks()
        {
            Errors = new List<string>();
        }

        public void ElementFinished(int elementId)
        {
            lock (m_Lock)
            {
                m_FinishCounts[elementId] = FinishCountLocked(elementId) + 1;
                Monitor.PulseAll(m_Lock);
            }
        }

        public int FinishCount(int elementId)
        {
            lock (m_Lock)
            {
                return FinishCountLocked(elementId);
            }
        }

        private int FinishCountLocked(int elementId)
        {
            int count;
            return m_FinishCounts.TryGetValue(elementId, out count) ? count : 0;
        }

        public bool WaitUntilFinished(int elementId, TimeSpan timeout)
        {
            DateTime end = DateTime.UtcNow + timeout;
            lock (m_Lock)
            {
                while (FinishCountLocked(elementId) == 0)
                {
                    TimeSpan left = end - DateTime.UtcNow;
                    if (left <= TimeSpan.Zero || !Monitor.Wait(m_Lock, left))
                        return FinishCountLocked(elementId) > 0;
                }
                return true;
            }
        }

        public void ErrorOccurred(int elementId, string errorMessage)
        {
            lock (m_Lock)
            {
                Errors.Add(errorMessage);
            }
        }

        public void AddMessage(MessageType messageType, string message) { }
    }
}
