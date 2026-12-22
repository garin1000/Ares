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
    /// Sets all properties of an image element at once. Never merged with an
    /// earlier change: every edit is its own undo step.
    /// </summary>
    public class ImageEffectChangeAction : Action
    {
        private readonly IImageEffect m_Image;
        private readonly ImageValues m_OldValues;
        private readonly ImageValues m_NewValues;

        public ImageEffectChangeAction(IImageEffect image, String filePath, ImageLayer layer,
            ImageFitMode fitMode, int maximumSizePercent, bool hidesOverlays)
        {
            m_Image = image;
            m_OldValues = new ImageValues(image.FilePath, image.Layer, image.FitMode, image.MaximumSizePercent, image.HidesOverlays);
            m_NewValues = new ImageValues(filePath, layer, fitMode, maximumSizePercent, hidesOverlays);
        }

        public override void Do(Ares.Data.IProject project)
        {
            m_NewValues.ApplyTo(m_Image);
            ElementChanges.Instance.ElementChanged(m_Image.Id);
            // no directory watcher for images: check the changed file here
            Ares.ModelInfo.ModelChecks.Instance.Check(Ares.ModelInfo.CheckType.File, project);
        }

        public override void Undo(Ares.Data.IProject project)
        {
            m_OldValues.ApplyTo(m_Image);
            ElementChanges.Instance.ElementChanged(m_Image.Id);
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
}
