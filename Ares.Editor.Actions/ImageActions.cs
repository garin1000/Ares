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
using Ares.Data;

namespace Ares.Editor.Actions
{
    /// <summary>
    /// Sets all properties of an image element at once. Every edit is its own
    /// undo step, except that a typed size may go on in the last change
    /// (SetMaximumSize).
    /// </summary>
    public class ImageEffectChangeAction : Action
    {
        private readonly IImageEffect m_Image;
        private readonly ImageValues m_OldValues;
        private ImageValues m_NewValues;
        private readonly bool m_FileChanged;

        public IImageEffect Image { get { return m_Image; } }

        /// <summary>Whether this change sets nothing but the maximum size.</summary>
        public bool ChangesOnlyMaximumSize
        {
            get { return m_OldValues.WithMaximumSize(m_NewValues.MaximumSizePercent).Equals(m_NewValues); }
        }

        /// <summary>
        /// Another maximum size for this change, e.g. while the size is typed
        /// digit by digit; call Do afterwards.
        /// </summary>
        public void SetMaximumSize(int maximumSizePercent)
        {
            m_NewValues = m_NewValues.WithMaximumSize(maximumSizePercent);
        }

        public ImageEffectChangeAction(IImageEffect image, String filePath, ImageLayer layer,
            ImageFitMode fitMode, int maximumSizePercent, bool hidesOverlays)
        {
            m_Image = image;
            m_OldValues = new ImageValues(image.FilePath, image.Layer, image.FitMode, image.MaximumSizePercent, image.HidesOverlays);
            m_NewValues = new ImageValues(filePath, layer, fitMode, maximumSizePercent, hidesOverlays);
            m_FileChanged = !String.Equals(image.FilePath, filePath, StringComparison.Ordinal);
        }

        public override void Do(Ares.Data.IProject project)
        {
            m_NewValues.ApplyTo(m_Image);
            ElementChanges.Instance.ElementChanged(m_Image.Id);
            CheckFiles(project);
        }

        public override void Undo(Ares.Data.IProject project)
        {
            m_OldValues.ApplyTo(m_Image);
            ElementChanges.Instance.ElementChanged(m_Image.Id);
            CheckFiles(project);
        }

        private void CheckFiles(Ares.Data.IProject project)
        {
            // no directory watcher for images: check a changed file here (the
            // other values need no check, and a spinner sends one change per step)
            if (m_FileChanged)
                Ares.ModelInfo.ModelChecks.Instance.Check(Ares.ModelInfo.CheckType.File, project);
        }

        private class ImageValues
        {
            private readonly String m_FilePath;
            private readonly ImageLayer m_Layer;
            private readonly ImageFitMode m_FitMode;
            private readonly int m_MaximumSizePercent;
            private readonly bool m_HidesOverlays;

            public ImageValues(String filePath, ImageLayer layer, ImageFitMode fitMode, int maximumSizePercent, bool hidesOverlays)
            {
                m_FilePath = filePath;
                m_Layer = layer;
                m_FitMode = fitMode;
                m_MaximumSizePercent = maximumSizePercent;
                m_HidesOverlays = hidesOverlays;
            }

            public int MaximumSizePercent { get { return m_MaximumSizePercent; } }

            public ImageValues WithMaximumSize(int maximumSizePercent)
            {
                return new ImageValues(m_FilePath, m_Layer, m_FitMode, maximumSizePercent, m_HidesOverlays);
            }

            public bool Equals(ImageValues other)
            {
                return String.Equals(m_FilePath, other.m_FilePath, StringComparison.Ordinal) && m_Layer == other.m_Layer
                    && m_FitMode == other.m_FitMode && m_MaximumSizePercent == other.m_MaximumSizePercent
                    && m_HidesOverlays == other.m_HidesOverlays;
            }

            public void ApplyTo(IImageEffect image)
            {
                image.FilePath = m_FilePath;
                image.Layer = m_Layer;
                image.FitMode = m_FitMode;
                image.MaximumSizePercent = m_MaximumSizePercent;
                image.HidesOverlays = m_HidesOverlays;
            }
        }
    }

    /// <summary>
    /// An image file dropped onto an image element: sets its file, keeps the
    /// other values, and replaces a still default title (e.g. "New Image")
    /// with the file name. One undo step.
    /// </summary>
    public class ImageFileDroppedAction : Action
    {
        private readonly ImageEffectChangeAction m_Change;
        private readonly ElementRenamedAction m_Rename;

        public ImageFileDroppedAction(IImageEffect image, IModeElement modeElement, String relativePath, String defaultTitle)
        {
            m_Change = new ImageEffectChangeAction(image, relativePath, image.Layer, image.FitMode, image.MaximumSizePercent, image.HidesOverlays);
            if (HasAutomaticTitle(image, defaultTitle))
                m_Rename = new ElementRenamedAction(image, modeElement, System.IO.Path.GetFileNameWithoutExtension(relativePath));
        }

        /// <summary>
        /// A title the user hasn't changed: the default one, or the name of the
        /// current file (as given by an earlier drop or by creating the element
        /// from the file).
        /// </summary>
        private static bool HasAutomaticTitle(IImageEffect image, String defaultTitle)
        {
            if (image.Title == defaultTitle)
                return true;
            return !String.IsNullOrEmpty(image.FilePath) && image.Title == System.IO.Path.GetFileNameWithoutExtension(image.FilePath);
        }

        public override void Do(Ares.Data.IProject project)
        {
            // renamed first: the file check of the change already reports the new title
            if (m_Rename != null)
                m_Rename.Do(project);
            m_Change.Do(project);
        }

        public override void Undo(Ares.Data.IProject project)
        {
            // the title first here too (not in reverse order): the file check of the
            // change reports the restored title; the two touch different properties
            if (m_Rename != null)
                m_Rename.Undo(project);
            m_Change.Undo(project);
        }
    }

    /// <summary>
    /// Sets the project's idle image (relative to the images directory, empty for none).
    /// </summary>
    public class SetProjectIdleImageAction : Action
    {
        private readonly IProject m_Project;
        private readonly String m_OldIdleImage;
        private readonly String m_NewIdleImage;

        public SetProjectIdleImageAction(IProject project, String newIdleImage)
        {
            m_Project = project;
            m_OldIdleImage = project.IdleImageFilePath;
            m_NewIdleImage = newIdleImage;
        }

        /// <summary>
        /// Whether setting this idle image would change the project.
        /// </summary>
        public static bool IsChange(IProject project, String newIdleImage)
        {
            return !String.Equals(project.IdleImageFilePath, newIdleImage ?? String.Empty, StringComparison.Ordinal);
        }

        public override void Do(Ares.Data.IProject project)
        {
            m_Project.IdleImageFilePath = m_NewIdleImage;
            // no directory watcher for images: check the changed file here
            Ares.ModelInfo.ModelChecks.Instance.Check(Ares.ModelInfo.CheckType.File, project);
        }

        public override void Undo(Ares.Data.IProject project)
        {
            m_Project.IdleImageFilePath = m_OldIdleImage;
            Ares.ModelInfo.ModelChecks.Instance.Check(Ares.ModelInfo.CheckType.File, project);
        }
    }
}
