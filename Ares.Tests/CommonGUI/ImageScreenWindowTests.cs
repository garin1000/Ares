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
using Ares.CommonGUI;
using Avalonia.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>
    /// The window's decisions that don't need a screen; showing it on a screen
    /// is a manual check (bugs/MANUAL_TESTS.md).
    /// </summary>
    [TestClass]
    public class ImageScreenWindowTests
    {
        [TestMethod]
        public void UserClosing_Refused()
        {
            Assert.IsFalse(ImageScreenWindow.MayClose(WindowCloseReason.WindowClosing, false));
        }

        [TestMethod]
        public void UnknownReason_NotByTheProgram_Refused()
        {
            Assert.IsFalse(ImageScreenWindow.MayClose(WindowCloseReason.Undefined, false));
        }

        [TestMethod]
        public void HostCloses_Allowed()
        {
            Assert.IsTrue(ImageScreenWindow.MayClose(WindowCloseReason.WindowClosing, true));
        }

        /// <summary>Guard: Avalonia marks the host's Close as programmatic, so the window really closes.</summary>
        [TestMethod]
        public void CloseWindow_Closes()
        {
            UiTest.Run(() =>
            {
                ImageScreenWindow window = new ImageScreenWindow();
                bool closed = false;
                window.Closed += (sender, e) => closed = true;
                window.Show();

                window.CloseWindow();

                Assert.IsTrue(closed);
            });
        }

        [TestMethod]
        public void ApplicationOrSystemEnds_Allowed()
        {
            Assert.IsTrue(ImageScreenWindow.MayClose(WindowCloseReason.ApplicationShutdown, false));
            Assert.IsTrue(ImageScreenWindow.MayClose(WindowCloseReason.OSShutdown, false));
            Assert.IsTrue(ImageScreenWindow.MayClose(WindowCloseReason.OwnerWindowClosing, false));
        }
    }
}
