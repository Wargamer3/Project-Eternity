using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// The model files a scene is loaded from. Asking for all of them before making the first model reads them at the same time,
    /// and a file used by several models is read once.
    /// </summary>
    public sealed class ModelLibrary
    {
        private readonly Dictionary<string, ModelFile> DicModelFileByPath;
        private readonly HashSet<string> SetUsedPath;
        private readonly object DiskLock;

        public ModelLibrary()
        {
            DicModelFileByPath = new Dictionary<string, ModelFile>(StringComparer.OrdinalIgnoreCase);
            SetUsedPath = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DiskLock = new object();
        }

        /// <summary>
        /// Starts reading a model file in the background, unless the library already holds it.
        /// </summary>
        public ModelFile Read(string FilePath)
        {
            SetUsedPath.Add(FilePath);
            if (DicModelFileByPath.TryGetValue(FilePath, out ModelFile KnownFile) && KnownFile.IsCurrent())
            {
                return KnownFile;
            }

            ModelFile NewFile = new ModelFile(FilePath, DiskLock);
            DicModelFileByPath[FilePath] = NewFile;
            return NewFile;
        }

        /// <summary>
        /// Forgets the files nobody asked for since the last call.
        /// </summary>
        public void ForgetUnusedFiles()
        {
            foreach (string KnownPath in new List<string>(DicModelFileByPath.Keys))
            {
                if (!SetUsedPath.Contains(KnownPath))
                {
                    DicModelFileByPath.Remove(KnownPath);
                }
            }

            SetUsedPath.Clear();
        }

        public void Clear()
        {
            DicModelFileByPath.Clear();
            SetUsedPath.Clear();
        }
    }
}
