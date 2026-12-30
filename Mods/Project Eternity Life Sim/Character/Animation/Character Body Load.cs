using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Graphics.Importing;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character body read off the game thread. A worker parses the model and decodes its images; each frame the game thread uploads part
    // of the images, then builds the body and waits for the clips of its first poses to be read, so wearing it costs no frame. Characters
    // waiting on the same model share one reading.
    public sealed class CharacterBodyLoad
    {
        // As much image data as a frame uploads, as buildings do.
        const int ImageUploadBytesPerFrame = 8 * 1024 * 1024;
        private static readonly Dictionary<string, Task<GltfPreparedModel>> DicPendingPreparationByPath;
        public readonly string ModelPath;
        private readonly GraphicsDevice Device;
        private readonly GltfModelImportOptions Import;
        private readonly HashSet<string> SetResidentImages;
        private readonly Task<GltfPreparedModel> Preparation;
        private readonly CharacterAnimation Owner;
        public LifeSimModel Body;

        static CharacterBodyLoad()
        {
            DicPendingPreparationByPath = new Dictionary<string, Task<GltfPreparedModel>>(StringComparer.OrdinalIgnoreCase);
        }

        public CharacterBodyLoad(GraphicsDevice Device, string ModelPath, CharacterAnimation Owner)
        {
            this.Device = Device;
            this.ModelPath = ModelPath;
            this.Owner = Owner;
            Import = CreateImportOptions(Device);
            SetResidentImages = Import.SharedImages.GetResidentKeys();
            string FullPath = Path.GetFullPath(ModelPath);
            if (!DicPendingPreparationByPath.TryGetValue(FullPath, out Preparation))
            {
                Preparation = Task.Run(PrepareModel);
                DicPendingPreparationByPath.Add(FullPath, Preparation);
            }
        }

        // The options every character body is read with: the clips in the animation folders, played from their files as they are needed.
        public static GltfModelImportOptions CreateImportOptions(GraphicsDevice Device)
        {
            string Folder = Path.Combine("Content", "Life Sim", "Characters", "Animations");
            string[] ArrayClips;
            if (Directory.Exists(Folder))
            {
                ArrayClips = Directory.GetFiles(Folder, "*.fbx", SearchOption.AllDirectories);
            }
            else
            {
                ArrayClips = Array.Empty<string>();
            }
            Array.Sort(ArrayClips, StringComparer.OrdinalIgnoreCase);
            GltfModelImportOptions Import = MixamoGltfImport.CreateOptions();
            Import.DeferredMixamoClips = ArrayClips;
            Import.SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset;
            Import.SharedImages = LifeSimRenderResources.Get(Device).CharacterImages;
            Import.LoadNormalMaps = true;
            Import.LoadMaterialMaps = true;
            return Import;
        }

        GltfPreparedModel PrepareModel()
        {
            // The people of a town all arrive at once: the picture on screen goes before their bodies. The pool gives the thread its usual priority back.
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
            GltfPreparedModel Prepared = new GltfPreparedModel(ModelPath, Import, SetResidentImages);
            FootprintSoles.Load(ModelPath);
            BodyColliderText.Load(ModelPath);
            return Prepared;
        }

        // Moves the reading on by a frame. True once the body is built and its first poses wait for no clip.
        public bool AdvanceReading()
        {
            if (Body != null)
            {
                return Body.HasReadPreparedAnimations();
            }

            if (!Preparation.IsCompleted)
            {
                return false;
            }

            GltfPreparedModel Prepared = Preparation.Result;
            if (!Import.SharedImages.HoldsImages(Prepared))
            {
                Import.SharedImages.UploadImages(Prepared, ImageUploadBytesPerFrame);
                return false;
            }

            string FullPath = Path.GetFullPath(ModelPath);
            if (DicPendingPreparationByPath.TryGetValue(FullPath, out Task<GltfPreparedModel> SharedPreparation) && SharedPreparation == Preparation)
            {
                DicPendingPreparationByPath.Remove(FullPath);
            }

            Import.PreparedModel = Prepared;
            Body = new LifeSimModel(Device, LifeSimRenderResources.Get(Device).Content, ModelPath, Import);
            Owner.PrepareFirstClips(Body);
            return false;
        }
    }
}
