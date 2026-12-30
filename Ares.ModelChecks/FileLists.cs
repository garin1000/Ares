/*
 Copyright (c) 2015  [Joerg Ruedenauer]
 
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
using Ares.Data;

namespace Ares.ModelInfo
{
    public enum DuplicateRemoval
    {
        None,
        PathBased,
        IdBased
    }

    public class FileLists : IElementVisitor
    {
        private Dictionary<String, IFileElement> m_Files;
        private DuplicateRemoval m_RemoveDuplicates;
        private HashSet<IElement> m_References = new HashSet<IElement>();
        private List<String> m_ImagePaths = new List<String>();
        private HashSet<String> m_ImagePathKeys = new HashSet<String>();
        // set by GetAllImagePaths: skips sound files (and their tags DB queries)
        private bool m_CollectImagesOnly;

        public FileLists()
            : this(DuplicateRemoval.PathBased)
        {
        }

        public FileLists(DuplicateRemoval removeDuplicates)
            : this(removeDuplicates, !OperatingSystem.IsWindows())
        {
        }

        internal FileLists(DuplicateRemoval removeDuplicates, bool caseSensitivePaths)
        {
            m_RemoveDuplicates = removeDuplicates;
            m_Files = new Dictionary<string, IFileElement>(caseSensitivePaths ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        }

        public IList<IFileElement> GetAllFiles(Object parents)
        {
            IProject project = parents as IProject;
            if (project != null)
            {
                return GetAllFiles(project);
            }
            IList<IXmlWritable> roots = parents as IList<IXmlWritable>;
            if (roots != null)
            {
                return GetAllFiles(roots);
            }
            return new List<IFileElement>();
        }

        public IList<IFileElement> GetAllFiles(IProject project)
        {
            foreach (IMode mode in project.GetModes())
            {
                foreach (IModeElement element in mode.GetElements())
                {
                    element.Visit(this);
                }
            }
            return new List<IFileElement>(m_Files.Values);
        }

        public IList<IFileElement> GetAllFiles(IList<IXmlWritable> roots)
        {
            foreach (IXmlWritable writable in roots)
            {
                IElement element = writable as IElement;
                if (element != null)
                {
                    element.Visit(this);
                }
                IMode mode = writable as IMode;
                if (mode != null)
                {
                    foreach (IModeElement modeElement in mode.GetElements())
                    {
                        modeElement.Visit(this);
                    }
                }
            }
            return new List<IFileElement>(m_Files.Values);
        }

        public IList<String> GetAllFilePaths(IProject project)
        {
            List<String> paths = new List<string>();
            foreach (IFileElement element in GetAllFiles(project))
            {
                String path = element.SoundFileType == SoundFileType.Music ?
                    Ares.Settings.Settings.Instance.MusicDirectory : Ares.Settings.Settings.Instance.SoundDirectory;
                path = System.IO.Path.Combine(path, element.FilePath);
                path = System.IO.Path.GetFullPath(path);
                paths.Add(path);
            }
            return paths;
        }

        /// <summary>
        /// As GetAllImagePaths(IProject), for a project or a list of exported elements.
        /// </summary>
        public IList<String> GetAllImagePaths(Object parents)
        {
            IProject project = parents as IProject;
            if (project != null)
            {
                return GetAllImagePaths(project);
            }
            // a collector of its own: this instance stays usable for GetAllFiles
            FileLists collector = new FileLists(m_RemoveDuplicates);
            collector.m_CollectImagesOnly = true;
            IList<IXmlWritable> roots = parents as IList<IXmlWritable>;
            if (roots != null)
            {
                collector.GetAllFiles(roots);
            }
            return new List<String>(collector.m_ImagePaths);
        }

        /// <summary>
        /// Full paths of all image files the project uses, each once, the idle
        /// image included. Paths outside the images directory are left out
        /// (the file checks report them).
        /// </summary>
        public IList<String> GetAllImagePaths(IProject project)
        {
            FileLists collector = new FileLists(m_RemoveDuplicates);
            collector.m_CollectImagesOnly = true;
            collector.AddImagePath(project.IdleImageFilePath);
            collector.GetAllFiles(project);
            return new List<String>(collector.m_ImagePaths);
        }

        private void AddImagePath(String relativePath)
        {
            String path;
            if (!Ares.Data.ImagePaths.TryResolve(Ares.Settings.Settings.Instance.ImagesDirectory, relativePath, out path))
                return;
            // Linux file names are case-sensitive
            String key = OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path;
            if (m_ImagePathKeys.Add(key))
            {
                m_ImagePaths.Add(path);
            }
        }

        public void VisitFileElement(IFileElement fileElement)
        {
            if (m_CollectImagesOnly)
                return;
            switch (m_RemoveDuplicates)
            {
                case DuplicateRemoval.PathBased:
                    {
                        String path;
                        if (fileElement.SoundFileType == SoundFileType.Music)
                        {
                            path = Ares.Settings.Settings.Instance.MusicDirectory;
                        }
                        else
                        {
                            path = Ares.Settings.Settings.Instance.SoundDirectory;
                        }
                        path = System.IO.Path.Combine(path, fileElement.FilePath);
                        path = System.IO.Path.GetFullPath(path);
                        if (!m_Files.ContainsKey(path))
                        {
                            m_Files.Add(path, fileElement);
                        }
                    }
                    break;
                case DuplicateRemoval.IdBased:
                    {
                        String key = "" + fileElement.Id;
                        if (!m_Files.ContainsKey(key))
                        {
                            m_Files.Add(key, fileElement);
                        }
                    }
                    break;
                case DuplicateRemoval.None:
                default:
                    m_Files.Add("" + m_Files.Count, fileElement);
                    break;
            }
        }

        public void VisitWebRadioElement(IWebRadioElement webRadio)
        {

        }

        public void VisitSequentialContainer(ISequentialContainer sequentialContainer)
        {
            foreach (ISequentialElement element in sequentialContainer.GetElements())
            {
                element.Visit(this);
            }
        }

        public void VisitParallelContainer(IElementContainer<IParallelElement> parallelContainer)
        {
            foreach (IParallelElement element in parallelContainer.GetElements())
            {
                element.Visit(this);
            }
        }

        public void VisitChoiceContainer(IElementContainer<IChoiceElement> choiceContainer)
        {
            foreach (IChoiceElement element in choiceContainer.GetElements())
            {
                element.Visit(this);
            }
        }

        public void VisitSequentialMusicList(ISequentialBackgroundMusicList musicList)
        {
            foreach (ISequentialElement element in musicList.GetElements())
            {
                element.Visit(this);
            }
        }

        public void VisitRandomMusicList(IRandomBackgroundMusicList musicList)
        {
            foreach (IChoiceElement element in musicList.GetElements())
            {
                element.Visit(this);
            }
        }

        public void VisitMacro(IMacro macro)
        {
        }

        public void VisitMacroCommand(IMacroCommand macroCommand)
        {
        }

        public void VisitReference(IReferenceElement reference)
        {
            if (!m_References.Contains(reference))
            {
                m_References.Add(reference);
                IElement referencedElement = Ares.Data.DataModule.ElementRepository.GetElement(reference.ReferencedId);
                if (referencedElement != null)
                {
                    referencedElement.Visit(this);
                }
                m_References.Remove(reference);
            }
        }

        public void VisitImageEffect(IImageEffect imageEffect)
        {
            // images are not sound files: only collected for GetAllImagePaths
            AddImagePath(imageEffect.FilePath);
        }

        public void VisitMusicByTags(IMusicByTags musicByTags)
        {
            if (m_CollectImagesOnly)
                return;
            foreach (String file in musicByTags.GetAllMatchingFiles())
            {
                IFileElement element = Ares.Data.DataModule.ElementFactory.CreateFileElement(file, SoundFileType.Music);
                element.Visit(this);
            }
        }
    }
}
