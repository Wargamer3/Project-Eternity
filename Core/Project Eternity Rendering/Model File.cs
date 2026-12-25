using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// A model file read in the background: the parsed file, its scene, the geometry of its meshes, its effect definition and its decoded pictures.
    /// Every model made from it gets its own GPU resources and its own animation, and the file is read only once.
    /// </summary>
    public sealed class ModelFile
    {
        // Decoding a large picture takes most of the time of a file, and several at once would fill the memory.
        private const int PicturesDecodedAtOnce = 4;

        public readonly string FilePath;
        private readonly DateTime WriteTime;
        private readonly object DiskLock;
        private readonly object ReadLock;
        private bool ReadEnded;
        private bool ReadSucceeded;
        internal GltfSceneData Scene;
        internal SceneTemplate Template;
        internal VisualEffectAnimation Definition;
        // The pictures by their index in the definition.
        internal GltfPreparedImage[] ArrayImage;
        internal readonly Dictionary<int, GltfMeshGeometry> DicGeometryByMesh;

        /// <summary>
        /// Starts reading the file. The files sharing a DiskLock come off the disk one after the other: a hard disk reading several at once spends its time moving between them.
        /// </summary>
        public ModelFile(string FilePath, object DiskLock)
        {
            this.FilePath = FilePath;
            this.DiskLock = DiskLock;
            WriteTime = File.GetLastWriteTimeUtc(FilePath);
            ReadLock = new object();
            DicGeometryByMesh = new Dictionary<int, GltfMeshGeometry>();
            ThreadPool.QueueUserWorkItem(Read);
        }

        /// <summary>
        /// False once the file was written again since it was read.
        /// </summary>
        public bool IsCurrent()
        {
            return File.GetLastWriteTimeUtc(FilePath) == WriteTime;
        }

        private void Read(object State)
        {
            try
            {
                ReadFile();
                ReadSucceeded = true;
            }
            catch (Exception)
            {
                // The model asking for this file reads it again itself, and reports what is wrong with it to its caller.
                ReadSucceeded = false;
            }

            lock (ReadLock)
            {
                ReadEnded = true;
                Monitor.PulseAll(ReadLock);
            }
        }

        private void ReadFile()
        {
            if (string.Equals(Path.GetExtension(FilePath), ".glb", StringComparison.OrdinalIgnoreCase))
            {
                byte[] ArrayFileByte;
                lock (DiskLock)
                {
                    ArrayFileByte = File.ReadAllBytes(FilePath);
                }

                Scene = new GltfSceneData(ModelRoot.ParseGLB(ArrayFileByte));
            }
            else
            {
                Scene = new GltfSceneData(FilePath, new GltfModelImportOptions());
            }

            Template = Scene.CreateSceneTemplate(true);
            Definition = VisualEffectAnimation.FromModel(Scene, NeutralEffectMetadata.Instance);
            foreach (Mesh ModelMesh in Scene.Root.LogicalMeshes)
            {
                DicGeometryByMesh.Add(ModelMesh.LogicalIndex, new GltfMeshGeometry(Scene, ModelMesh));
            }

            ArrayImage = new GltfPreparedImage[Definition.Images.Count];
            HashSet<int> SetImageIndex = new HashSet<int>();
            List<Texture> ListTexture = new List<Texture>();
            foreach (Texture ModelTexture in Scene.Root.LogicalTextures)
            {
                if (SetImageIndex.Add(Definition.TextureToImage[ModelTexture.LogicalIndex]))
                {
                    ListTexture.Add(ModelTexture);
                }
            }

            ParallelOptions DecodeOptions = new ParallelOptions();
            DecodeOptions.MaxDegreeOfParallelism = PicturesDecodedAtOnce;
            Parallel.ForEach(ListTexture, DecodeOptions, PrepareImage);
        }

        private void PrepareImage(Texture ModelTexture)
        {
            GltfImage.ColorProcessings ColorProcessing = GltfImage.ColorProcessings.Premultiplied;
            if (Definition.UsesStraightImages())
            {
                ColorProcessing = GltfImage.ColorProcessings.Straight;
            }

            int ImageIndex = Definition.TextureToImage[ModelTexture.LogicalIndex];
            ArrayImage[ImageIndex] = new GltfPreparedImage(string.Empty, Definition.Images[ImageIndex].Name, ModelTexture.PrimaryImage.Content.Content, ColorProcessing, 0f, false);
        }

        /// <summary>
        /// Waits for the end of the reading. False when the file couldn't be read.
        /// </summary>
        internal bool WaitUntilRead()
        {
            lock (ReadLock)
            {
                while (!ReadEnded)
                {
                    Monitor.Wait(ReadLock);
                }
            }

            return ReadSucceeded;
        }
    }
}
