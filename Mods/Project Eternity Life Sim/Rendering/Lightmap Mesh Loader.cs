using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Reads the models of a bake again with their vertices kept, as the shown copies drop them after upload, a few per frame.
    // Release lets the models go once their triangles are placed; their color maps live on in the shared image cache.
    public class LightmapMeshLoader
    {
        readonly GraphicsDevice Device;
        readonly List<string> ListModelPath;
        readonly Dictionary<string, LightmapMesh> DicMeshByPath;
        readonly List<GltfModel> ListBakeModel;
        int NextPath;

        public LightmapMeshLoader(GraphicsDevice Device)
        {
            this.Device = Device;
            ListModelPath = new List<string>();
            DicMeshByPath = new Dictionary<string, LightmapMesh>(StringComparer.OrdinalIgnoreCase);
            ListBakeModel = new List<GltfModel>();
        }

        public void Start(List<string> ListModelPath)
        {
            Release();
            this.ListModelPath.AddRange(ListModelPath);
            NextPath = 0;
        }

        // Reads models for about Milliseconds, and at least one. Returns true once every model is read.
        public bool Load(double Milliseconds)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            Stopwatch LoadTime = Stopwatch.StartNew();
            int FirstPath = NextPath;
            while (NextPath < ListModelPath.Count && (LoadTime.Elapsed.TotalMilliseconds < Milliseconds || NextPath == FirstPath))
            {
                string ModelPath = ListModelPath[NextPath];
                NextPath++;
                if (DicMeshByPath.ContainsKey(ModelPath))
                {
                    continue;
                }

                GltfModelImportOptions Shown = Resources.PlacedModelOptions;
                GltfModelImportOptions Options = new GltfModelImportOptions { UseRigidLighting = true, UseAuthoredLods = Shown.UseAuthoredLods, KeepMeshVertices = true,
                    SkinnedEffectAsset = Shown.SkinnedEffectAsset, SharedImages = Shown.SharedImages, ColorProcessing = Shown.ColorProcessing };
                LifeSimModel BakeModel = new LifeSimModel(Device, Resources.Content, ModelPath, Options);
                ListBakeModel.Add(BakeModel);
                DicMeshByPath.Add(ModelPath, BakeModel.CopyLightmapMesh());
            }

            return NextPath >= ListModelPath.Count;
        }

        // The share of the models read, from 0 to 1.
        public float Progress()
        {
            return Convert.ToSingle(NextPath) / Math.Max(1, ListModelPath.Count);
        }

        public LightmapMesh MeshOf(string ModelPath)
        {
            return DicMeshByPath[ModelPath];
        }

        public void Release()
        {
            foreach (GltfModel BakeModel in ListBakeModel)
            {
                BakeModel.Dispose();
            }

            ListBakeModel.Clear();
            ListModelPath.Clear();
            DicMeshByPath.Clear();
            NextPath = 0;
        }
    }
}
