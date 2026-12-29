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
using System.Reflection;
using Avalonia.Controls;
using Ares.CommonGUI;
using Ares.Data;
using Ares.Editor.ElementEditors;
using Ares.Tests.CommonGUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AresSettings = Ares.Settings.Settings;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;
using Size = System.Drawing.Size;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// The values of an image element: each change is one undo step, the
    /// options fit the layer, and the preview shows the element as the image
    /// screen would.
    /// </summary>
    [TestClass]
    public class ImageEffectControlTests
    {
        private const string DefaultTitle = "New Image";
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly string ImagesDir = Path.Combine(Root, "AresTest", "ControlImages");
        private static readonly Size PreviewScreen = new Size(1600, 1200);

        private Window m_Window;
        private ImageEffectControl m_Control;
        private IImageEffect m_Element;
        private IModeElement m_ModeElement;
        private UiQueue m_Ui;
        private string m_OldImagesDir;

        [TestInitialize]
        public void CreateControl()
        {
            UiTest.Run(() =>
            {
                Ares.Editor.Actions.Actions.Instance.Clear();
                m_OldImagesDir = AresSettings.Instance.ImagesDirectory;
                AresSettings.Instance.ImagesDirectory = ImagesDir;
                IProject project = DataModule.ProjectManager.CreateProject("Test");
                m_Element = DataModule.ElementFactory.CreateImageEffect("tavern");
                m_Element.FilePath = "tavern.jpg";
                m_Element.Layer = ImageLayer.Background;
                m_Element.FitMode = ImageFitMode.Fit;
                m_Element.MaximumSizePercent = 50;
                m_Element.HidesOverlays = true;
                m_ModeElement = DataModule.ElementFactory.CreateModeElement("tavern", m_Element);
                project.AddMode("Mode").AddElement(m_ModeElement);

                m_Ui = new UiQueue();
                ImageThumbnail thumbnail = new ImageThumbnail(error => { }, m_Ui.Post, Load);
                m_Control = new ImageEffectControl(thumbnail, () => PreviewScreen);
                m_Window = new Window { Content = m_Control };
                m_Window.Show();
                m_Control.SetElement(m_Element, project, m_ModeElement);
            });
        }

        [TestCleanup]
        public void CloseWindow()
        {
            UiTest.Run(() =>
            {
                m_Control.Close();
                m_Window.Close();
                AresSettings.Instance.ImagesDirectory = m_OldImagesDir;
            });
        }

        [TestMethod]
        public void SetElement_ShowsTheValues()
        {
            UiTest.Run(() =>
            {
                Assert.AreEqual("tavern.jpg", Get<TextBox>("fileBox").Text);
                Assert.AreEqual(0, Get<ComboBox>("layerBox").SelectedIndex);
                Assert.AreEqual(0, Get<ComboBox>("fitModeBox").SelectedIndex);
                Assert.AreEqual(50m, Get<NumericUpDown>("maximumSizeBox").Value);
                Assert.IsTrue(Get<CheckBox>("hidesOverlaysBox").IsChecked == true);
            });
        }

        [TestMethod]
        public void SetElement_WithoutFile_ShowsTheHint()
        {
            UiTest.Run(() =>
            {
                IImageEffect empty = DataModule.ElementFactory.CreateImageEffect(DefaultTitle);

                m_Control.SetElement(empty, null, null);

                TextBox fileBox = Get<TextBox>("fileBox");
                Assert.IsTrue(String.IsNullOrEmpty(fileBox.Text), "previous element's file still shown");
                Assert.AreEqual(Ares.Editor.Controls.UIStrings.ImageEffectControl_fileDropHint, fileBox.PlaceholderText);
            });
        }

        [TestMethod]
        public void LayerChanged_StoredAsOneUndoStep()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("layerBox").SelectedIndex = 1;

                Assert.AreEqual(ImageLayer.Overlay, m_Element.Layer);
                Ares.Editor.Actions.Actions.Instance.Undo(null);
                Assert.AreEqual(ImageLayer.Background, m_Element.Layer);
                Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo, "more than one undo step");
            });
        }

        [TestMethod]
        public void FitModeChanged_Stored()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("fitModeBox").SelectedIndex = 2;

                Assert.AreEqual(ImageFitMode.Stretch, m_Element.FitMode);
            });
        }

        [TestMethod]
        public void MaximumSizeChanged_Stored()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("layerBox").SelectedIndex = 1;

                Get<NumericUpDown>("maximumSizeBox").Value = 30;

                Assert.AreEqual(30, m_Element.MaximumSizePercent);
            });
        }

        [TestMethod]
        public void MaximumSizeTyped_OneUndoStep()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("layerBox").SelectedIndex = 1;
                NumericUpDown box = Get<NumericUpDown>("maximumSizeBox");

                // typing "35": the box takes each keystroke
                box.Value = 3;
                box.Value = 35;

                Assert.AreEqual(35, m_Element.MaximumSizePercent);
                Ares.Editor.Actions.Actions.Instance.Undo(null);
                Assert.AreEqual(50, m_Element.MaximumSizePercent);
                Assert.AreEqual(ImageLayer.Overlay, m_Element.Layer, "the layer change was undone, too");
            });
        }

        [TestMethod]
        public void MaximumSizeWithFraction_StoredAndShownRounded()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("layerBox").SelectedIndex = 1;
                NumericUpDown box = Get<NumericUpDown>("maximumSizeBox");

                box.Value = 30.6m;

                Assert.AreEqual(31, m_Element.MaximumSizePercent);
                Assert.AreEqual(31m, box.Value);
            });
        }

        [TestMethod]
        public void MaximumSizeEmptied_StoredValueShownAgain()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("layerBox").SelectedIndex = 1;
                NumericUpDown box = Get<NumericUpDown>("maximumSizeBox");

                box.Value = null;

                Assert.AreEqual(50, m_Element.MaximumSizePercent);
                Assert.AreEqual(50m, box.Value);
            });
        }

        [TestMethod]
        public void SetElement_None_Accepted()
        {
            UiTest.Run(() =>
            {
                m_Control.SetElement(null, null, null);

                Get<ComboBox>("layerBox").SelectedIndex = 1;

                Assert.AreEqual(ImageLayer.Background, m_Element.Layer, "the previous element changed");
            });
        }

        [TestMethod]
        public void HidesOverlaysChanged_Stored()
        {
            UiTest.Run(() =>
            {
                Get<CheckBox>("hidesOverlaysBox").IsChecked = false;

                Assert.IsFalse(m_Element.HidesOverlays);
            });
        }

        [TestMethod]
        public void TwoChanges_TwoUndoSteps()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("fitModeBox").SelectedIndex = 1;
                Get<ComboBox>("fitModeBox").SelectedIndex = 2;

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                Assert.AreEqual(ImageFitMode.Fill, m_Element.FitMode);
            });
        }

        [TestMethod]
        public void Background_OnlyHidingOverlaysEnabled()
        {
            UiTest.Run(() =>
            {
                Assert.IsFalse(Get<NumericUpDown>("maximumSizeBox").IsEnabled);
                Assert.IsTrue(Get<CheckBox>("hidesOverlaysBox").IsEnabled);
            });
        }

        [TestMethod]
        public void Overlay_OnlyMaximumSizeEnabled()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("layerBox").SelectedIndex = 1;

                Assert.IsTrue(Get<NumericUpDown>("maximumSizeBox").IsEnabled);
                Assert.IsFalse(Get<CheckBox>("hidesOverlaysBox").IsEnabled);
            });
        }

        [TestMethod]
        public void Undo_ControlsShowTheRestoredValues()
        {
            UiTest.Run(() =>
            {
                Get<ComboBox>("layerBox").SelectedIndex = 1;

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                Assert.AreEqual(0, Get<ComboBox>("layerBox").SelectedIndex);
                Assert.IsFalse(Get<NumericUpDown>("maximumSizeBox").IsEnabled);
            });
        }

        [TestMethod]
        public void DropImage_SetsTheFileAndRenamesAnAutomaticTitle()
        {
            UiTest.Run(() =>
            {
                bool dropped = m_Control.DropImage("harbour.png", DefaultTitle);

                Assert.IsTrue(dropped);
                Assert.AreEqual("harbour.png", m_Element.FilePath);
                Assert.AreEqual("harbour", m_ModeElement.Title);
                Assert.AreEqual("harbour.png", Get<TextBox>("fileBox").Text);
            });
        }

        [TestMethod]
        public void DropImage_SameFile_NoUndoStep()
        {
            UiTest.Run(() =>
            {
                bool dropped = m_Control.DropImage("tavern.jpg", DefaultTitle);

                Assert.IsFalse(dropped);
                Assert.IsFalse(Ares.Editor.Actions.Actions.Instance.CanUndo);
            });
        }

        [TestMethod]
        public void Preview_ShowsTheElementOnAScreenShapedArea()
        {
            UiTest.Run(() =>
            {
                ImageThumbnail thumbnail = m_Control.Thumbnail;
                Assert.IsTrue(m_Ui.PumpUntil(() => thumbnail.View.Background != null), "preview not shown");
                Assert.AreEqual(PreviewScreen, thumbnail.View.ScreenSize);

                Get<ComboBox>("layerBox").SelectedIndex = 1;
                Get<NumericUpDown>("maximumSizeBox").Value = 40;

                Assert.IsTrue(m_Ui.PumpUntil(() => thumbnail.View.Overlays.Count == 1 && thumbnail.View.Overlays[0].MaximumSizePercent == 40),
                    "preview doesn't show the overlay with its size");
            });
        }

        [TestMethod]
        public void Preview_FollowsAnUndo()
        {
            UiTest.Run(() =>
            {
                ImageThumbnail thumbnail = m_Control.Thumbnail;
                Get<ComboBox>("fitModeBox").SelectedIndex = 1;
                Assert.IsTrue(m_Ui.PumpUntil(() => thumbnail.View.Background != null && thumbnail.View.Background.FitMode == ImageFitMode.Fill));

                Ares.Editor.Actions.Actions.Instance.Undo(null);

                Assert.IsTrue(m_Ui.PumpUntil(() => thumbnail.View.Background.FitMode == ImageFitMode.Fit), "preview not updated after undo");
            });
        }

        private T Get<T>(string name)
        {
            return (T)typeof(ImageEffectControl).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(m_Control);
        }

        private static AvaloniaBitmap Load(string filePath, Size maximumSize, out string errorMessage)
        {
            errorMessage = null;
            return new Avalonia.Media.Imaging.WriteableBitmap(new Avalonia.PixelSize(10, 10), new Avalonia.Vector(96, 96),
                Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul);
        }
    }
}
