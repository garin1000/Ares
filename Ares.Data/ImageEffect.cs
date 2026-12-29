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

namespace Ares.Data
{
    class ImageEffect : ElementBase, IImageEffect
    {
        private const int DefaultMaximumSizePercent = 80;

        internal ImageEffect(int elementId, String title)
            : base(elementId)
        {
            Title = title;
            SetDefaults();
        }

        internal ImageEffect(System.Xml.XmlReader reader)
            : base(reader)
        {
            SetDefaults();
            FilePath = reader.GetAttribute("FilePath") ?? String.Empty;
            Layer = ParseName(reader.GetAttribute("Layer"), ImageLayer.Background);
            FitMode = ParseName(reader.GetAttribute("FitMode"), ImageFitMode.Fit);
            MaximumSizePercent = reader.GetIntegerAttributeOrDefault("MaximumSizePercent", DefaultMaximumSizePercent);
            HidesOverlays = reader.GetBooleanAttributeOrDefault("HidesOverlays", true);
            reader.ReadOuterXml();
        }

        public String FilePath { get; set; }

        public ImageLayer Layer { get; set; }

        public ImageFitMode FitMode { get; set; }

        public int MaximumSizePercent
        {
            get { return m_MaximumSizePercent; }
            set { m_MaximumSizePercent = Math.Max(1, Math.Min(100, value)); }
        }

        public bool HidesOverlays { get; set; }

        public override void WriteToXml(System.Xml.XmlWriter writer)
        {
            writer.WriteStartElement("ImageEffect");
            DoWriteToXml(writer);
            writer.WriteAttributeString("FilePath", FilePath);
            writer.WriteAttributeString("Layer", Layer.ToString());
            writer.WriteAttributeString("FitMode", FitMode.ToString());
            writer.WriteAttributeString("MaximumSizePercent", MaximumSizePercent.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("HidesOverlays", HidesOverlays ? "true" : "false");
            writer.WriteEndElement();
        }

        public override void Visit(IElementVisitor visitor)
        {
            visitor.VisitImageEffect(this);
        }

        private void SetDefaults()
        {
            FilePath = String.Empty;
            Layer = ImageLayer.Background;
            FitMode = ImageFitMode.Fit;
            MaximumSizePercent = DefaultMaximumSizePercent;
            HidesOverlays = true;
        }

        /// <summary>
        /// Enums are stored by name; unknown names and numbers give the default.
        /// </summary>
        private static T ParseName<T>(String name, T defaultValue) where T : struct
        {
            if (String.IsNullOrEmpty(name))
                return defaultValue;
            foreach (String knownName in Enum.GetNames(typeof(T)))
            {
                if (knownName == name)
                    return (T)Enum.Parse(typeof(T), name);
            }
            return defaultValue;
        }

        private int m_MaximumSizePercent;
    }
}
