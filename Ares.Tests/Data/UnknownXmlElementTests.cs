/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer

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
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Ares.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Data
{
    /// <summary>
    /// A file from a newer version contains element types this version doesn't
    /// know (M1): they are skipped, everything else loads. Project files are
    /// indented, exported data may be single-line; both are checked.
    /// </summary>
    [TestClass]
    public class UnknownXmlElementTests
    {
        private string m_TempDir;

        [TestInitialize]
        public void SetUp()
        {
            m_TempDir = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_TempDir);
        }

        [TestCleanup]
        public void TearDown()
        {
            if (Directory.Exists(m_TempDir))
                Directory.Delete(m_TempDir, true);
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void UnknownElementInSequential_Skipped_FollowingSiblingKept(bool indented)
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            AddFiles(container, "First", "Second", "Third");

            ISequentialContainer loaded = (ISequentialContainer)ReloadWithUnknownElement(container, "Sequential", 0, indented);

            CollectionAssert.AreEqual(new[] { "Second", "Third" }, Titles(loaded.GetElements()));
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void UnknownElementAsLastChild_ContainerLoads(bool indented)
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            AddFiles(container, "First", "Second", "Third");

            ISequentialContainer loaded = (ISequentialContainer)ReloadWithUnknownElement(container, "Sequential", 2, indented);

            CollectionAssert.AreEqual(new[] { "First", "Second" }, Titles(loaded.GetElements()));
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void UnknownElementInParallelAndChoice_Skipped(bool indented)
        {
            IElementContainer<IParallelElement> parallel = DataModule.ElementFactory.CreateParallelContainer("Parallel");
            AddFiles(parallel, "First", "Second");
            IElementContainer<IChoiceElement> choice = DataModule.ElementFactory.CreateChoiceContainer("Choice");
            AddFiles(choice, "First", "Second");

            var loadedParallel = (IElementContainer<IParallelElement>)ReloadWithUnknownElement(parallel, "Parallel", 0, indented);
            var loadedChoice = (IElementContainer<IChoiceElement>)ReloadWithUnknownElement(choice, "Choice", 0, indented);

            CollectionAssert.AreEqual(new[] { "Second" }, Titles(loadedParallel.GetElements()));
            CollectionAssert.AreEqual(new[] { "Second" }, Titles(loadedChoice.GetElements()));
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void UnknownTopLevelModeElement_DroppedOthersKept(bool indented)
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            IMode mode = project.AddMode("Mode");
            mode.AddElement(CreateModeElement("First"));
            mode.AddElement(CreateModeElement("Second"));
            XmlDocument document = SaveProject(project);
            XmlElement firstModeElement = (XmlElement)document.GetElementsByTagName("ModeElement")[0];
            ReplaceFirstChildElement(firstModeElement, document.CreateElement("FooElement"));

            IProject loaded = LoadProject(document, indented);

            CollectionAssert.AreEqual(new[] { "Second" }, loaded.GetModes()[0].GetElements().Select(e => e.Title).ToList());
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void UnknownChildOfProject_Ignored(bool indented) // (G)
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            IMode mode = project.AddMode("Mode");
            mode.AddElement(CreateModeElement("First"));
            XmlDocument document = SaveProject(project);
            document.DocumentElement.PrependChild(document.CreateElement("FooElement"));

            IProject loaded = LoadProject(document, indented);

            Assert.AreEqual(1, loaded.GetModes().Count);
            CollectionAssert.AreEqual(new[] { "First" }, loaded.GetModes()[0].GetElements().Select(e => e.Title).ToList());
        }

        private static void AddFiles<T>(IElementContainer<T> container, params string[] titles) where T : IContainerElement
        {
            foreach (string title in titles)
            {
                IFileElement file = DataModule.ElementFactory.CreateFileElement(title + ".mp3", SoundFileType.Music);
                file.Title = title;
                container.AddElement(file);
            }
        }

        private static IModeElement CreateModeElement(string title)
        {
            IFileElement file = DataModule.ElementFactory.CreateFileElement(title + ".mp3", SoundFileType.Music);
            return DataModule.ElementFactory.CreateModeElement(title, file);
        }

        private static List<string> Titles<T>(IList<T> elements) where T : IContainerElement
        {
            return elements.Select(e => e.InnerElement != null ? e.InnerElement.Title : "<no inner element>").ToList();
        }

        /// <summary>
        /// Exports the container, replaces the content of its index-th wrapper by
        /// an unknown element and imports it again.
        /// </summary>
        private static IXmlWritable ReloadWithUnknownElement(IXmlWritable container, string wrapperName, int index, bool indented)
        {
            StringBuilder exported = new StringBuilder();
            DataModule.ProjectManager.ExportElements(new List<IXmlWritable> { container }, exported);
            XmlDocument document = new XmlDocument();
            document.LoadXml(exported.ToString());
            XmlElement wrapper = (XmlElement)document.GetElementsByTagName(wrapperName)[index];
            ReplaceFirstChildElement(wrapper, document.CreateElement("FooElement"));
            try
            {
                IList<IXmlWritable> imported = DataModule.ProjectManager.ImportElementsFromString(Serialize(document, indented));
                return imported[0];
            }
            catch (Exception ex)
            {
                Assert.Fail("loading failed: " + ex.Message);
                return null;
            }
        }

        private static void ReplaceFirstChildElement(XmlElement parent, XmlElement replacement)
        {
            XmlNode child = parent.ChildNodes.Cast<XmlNode>().First(node => node.NodeType == XmlNodeType.Element);
            parent.ReplaceChild(replacement, child);
        }

        private XmlDocument SaveProject(IProject project)
        {
            string fileName = Path.Combine(m_TempDir, "original.ares");
            DataModule.ProjectManager.SaveProject(project, fileName);
            XmlDocument document = new XmlDocument();
            document.Load(fileName);
            return document;
        }

        private IProject LoadProject(XmlDocument document, bool indented)
        {
            string fileName = Path.Combine(m_TempDir, "changed.ares");
            File.WriteAllText(fileName, Serialize(document, indented), new UTF8Encoding(false));
            try
            {
                return DataModule.ProjectManager.LoadProject(fileName);
            }
            catch (Exception ex)
            {
                Assert.Fail("loading failed: " + ex.Message);
                return null;
            }
        }

        private static string Serialize(XmlDocument document, bool indented)
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.Indent = indented;
            using (XmlWriter writer = XmlWriter.Create(result, settings))
            {
                document.Save(writer);
            }
            return result.ToString();
        }
    }
}
