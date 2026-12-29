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
using System.IO;
using System.Linq;
using Ares.CommonGUI;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.CommonGUI
{
    /// <summary>The images folder on the General page of the settings dialog, next to music and sounds.</summary>
    [TestClass]
    public class SettingsDialogTests
    {
        private static readonly string ImagesDir = Path.Combine(Path.GetTempPath(), "AresTestPictures");
        private static readonly string OtherImagesDir = Path.Combine(Path.GetTempPath(), "AresTestOtherPictures");

        private static void Run(Action test)
        {
            UiTest.Run(() =>
            {
                string oldImagesDir = Ares.Settings.Settings.Instance.ImagesDirectory;
                ThemeVariant oldTheme = Application.Current.RequestedThemeVariant;
                try
                {
                    test();
                }
                finally
                {
                    Ares.Settings.Settings.Instance.ImagesDirectory = oldImagesDir;
                    Application.Current.RequestedThemeVariant = oldTheme;
                }
            });
        }

        [TestMethod]
        public void ImagesDirectory_ShownFromTheSettings()
        {
            Run(() =>
            {
                Ares.Settings.Settings.Instance.ImagesDirectory = ImagesDir;

                SettingsDialog dialog = new SettingsDialog(Ares.Settings.Settings.Instance, new Ares.Settings.BasicSettings());

                TextBlock label = dialog.FindControl<TextBlock>("imagesDirLabel");
                Assert.IsNotNull(label, "no images folder on the General page");
                Assert.AreEqual(ImagesDir, label.Text);
            });
        }

        [TestMethod]
        public void Ok_ImagesDirectoryStored()
        {
            Run(() =>
            {
                Ares.Settings.Settings.Instance.ImagesDirectory = ImagesDir;
                SettingsDialog dialog = new SettingsDialog(Ares.Settings.Settings.Instance, new Ares.Settings.BasicSettings());
                TextBlock label = dialog.FindControl<TextBlock>("imagesDirLabel");
                Assert.IsNotNull(label, "no images folder on the General page");
                label.Text = OtherImagesDir;
                dialog.Show();
                try
                {
                    Button ok = dialog.GetVisualDescendants().OfType<Button>().First(button => button.IsDefault);
                    ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

                    Assert.AreEqual(DialogResult.OK, dialog.DialogResult, "dialog not confirmed");
                    Assert.AreEqual(OtherImagesDir, Ares.Settings.Settings.Instance.ImagesDirectory);
                }
                finally
                {
                    dialog.Close();
                }
            });
        }
    }
}
