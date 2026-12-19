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
using System.Drawing;
using System.Windows.Forms;

namespace Ares.CommonGUI
{
    /// <summary>
    /// The borderless window on the image screen. It never takes the focus,
    /// isn't in the taskbar or in Alt+Tab, and reports display changes.
    /// All window styles are set before the handle exists, so the handle is
    /// never recreated (ImageDisplayFanOut relies on that).
    /// </summary>
    internal sealed class ImageScreenForm : Form
    {
        private const int WM_DISPLAYCHANGE = 0x007E;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        public ImageScreenForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black;
            Text = "Ares Images";
            View = new ImageCompositionView();
            View.Dock = DockStyle.Fill;
            Controls.Add(View);
        }

        public ImageCompositionView View { get; private set; }

        /// <summary>Raised on the form's thread when the screens changed.</summary>
        public event EventHandler DisplayChanged;

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                // topmost by style, not by the TopMost property, which may activate the window
                parameters.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST;
                return parameters;
            }
        }

        /// <summary>
        /// Alt+F4 or another program must not close the image screen for the
        /// rest of the session; the host disposes the window itself.
        /// </summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_DISPLAYCHANGE && DisplayChanged != null)
                DisplayChanged(this, EventArgs.Empty);
        }
    }
}
