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
using System.Diagnostics;
using System.Threading;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// Stands for the UI thread's dispatcher: posts wait until the test pumps
    /// them on its own thread.
    /// </summary>
    internal class UiQueue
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

        /// <summary>Pumps until the condition holds, at most 3 seconds.</summary>
        public bool PumpUntil(Func<bool> condition)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 3000)
            {
                Pump();
                if (condition())
                    return true;
                Thread.Sleep(5);
            }
            return condition();
        }

        /// <summary>The UI thread takes no more posts.</summary>
        public void Close()
        {
            m_Closed = true;
        }

        /// <summary>Posting throws, as a dispatcher that is shut down may.</summary>
        public void ThrowOnPost()
        {
            m_Throwing = true;
        }
    }
}
