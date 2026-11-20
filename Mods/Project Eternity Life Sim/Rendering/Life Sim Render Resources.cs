using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LifeSimRenderResources : IDisposable
    {
        private static readonly Dictionary<GraphicsDevice, LifeSimRenderResources> DicActiveResources;
        private static readonly List<LifeSimRenderResources> ListResources;
        public readonly GraphicsDevice Device;
        private readonly bool OwnsContent;
        private Effect ForestEffect;
        private bool IsDisposed;
        public readonly ContentManager Content;
        public readonly CharacterShadow Shadows;
        public readonly ForestDraw Forest;
        public readonly ForestModelBatches ForestBatches;
        public readonly Dictionary<string, LifeSimForestModel> DicForestModel;
        public readonly Dictionary<string, FbxModel> DicForestFbxModel;
        public readonly Dictionary<string, GltfModel> DicPlacedModel;
        public readonly Dictionary<string, FbxModel> DicPlacedFbxModel;
        public readonly HashSet<string> UnreadablePlacedModels;
        public readonly Dictionary<string, FbxModel> DicLandmarkModel;
        public readonly Dictionary<string, GltfModel> DicWeaponModel;
        public readonly Dictionary<string, FbxModel> DicWeaponFbxModel;
        public readonly HashSet<string> UnreadableLandmarkModels;
        public readonly Dictionary<string, FbxModel> DicMeshTerrainModel;
        public readonly HashSet<string> UnreadableMeshTerrainModels;
        public LifeSimModel BikeModel;
        public bool BikeUnavailable;
        public VertexBuffer PlacedBoxVertices;
        public IndexBuffer PlacedBoxIndices;
        public BasicEffect PlacedBoxEffect;

        static LifeSimRenderResources()
        {
            DicActiveResources = new Dictionary<GraphicsDevice, LifeSimRenderResources>();
            ListResources = new List<LifeSimRenderResources>();
        }

        private LifeSimRenderResources(GraphicsDevice Device, ContentManager Content, bool OwnsContent)
        {
            this.Device = Device;
            this.Content = Content;
            this.OwnsContent = OwnsContent;
            Shadows = new CharacterShadow(Content);
            Forest = new ForestDraw(Content);
            ForestBatches = new ForestModelBatches();
            DicForestModel = new Dictionary<string, LifeSimForestModel>(StringComparer.OrdinalIgnoreCase);
            DicForestFbxModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            DicPlacedModel = new Dictionary<string, GltfModel>(StringComparer.OrdinalIgnoreCase);
            DicPlacedFbxModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            UnreadablePlacedModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DicLandmarkModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            DicWeaponModel = new Dictionary<string, GltfModel>(StringComparer.OrdinalIgnoreCase);
            DicWeaponFbxModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            UnreadableLandmarkModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DicMeshTerrainModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            UnreadableMeshTerrainModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Device.Disposing += OnDeviceDisposing;
        }

        public static LifeSimRenderResources Get(GraphicsDevice Device)
        {
            LifeSimRenderResources Resources;
            if (!DicActiveResources.TryGetValue(Device, out Resources))
            {
                ContentManager Content = new ContentManager(new ModelGraphicsServices(Device), Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content"));
                Resources = new LifeSimRenderResources(Device, Content, true);
                ListResources.Add(Resources);
                DicActiveResources.Add(Device, Resources);
            }
            return Resources;
        }

        public static LifeSimRenderResources Get(GraphicsDevice Device, ContentManager Content)
        {
            foreach (LifeSimRenderResources Resources in ListResources)
            {
                if (Resources.Device == Device && Resources.Content == Content)
                {
                    return Resources;
                }
            }
            LifeSimRenderResources ContentResources = new LifeSimRenderResources(Device, Content, false);
            ListResources.Add(ContentResources);
            if (!DicActiveResources.ContainsKey(Device))
            {
                DicActiveResources.Add(Device, ContentResources);
            }
            return ContentResources;
        }

        // Select the host for device-only drawing calls without releasing another host's models.
        public static void SetContent(GraphicsDevice Device, ContentManager Content)
        {
            DicActiveResources[Device] = Get(Device, Content);
        }

        public static void ResetForestBatches()
        {
            foreach (LifeSimRenderResources Resources in ListResources)
            {
                Resources.Forest.Reset();
                Resources.ForestBatches.Clear();
            }
        }

        public static void ReleaseResources(GraphicsDevice Device, ContentManager Content)
        {
            foreach (LifeSimRenderResources Resources in ListResources)
            {
                if (Resources.Device == Device && Resources.Content == Content)
                {
                    Resources.Dispose();
                    return;
                }
            }
        }

        public static void ForgetForestChunk(MapInfo Chunk)
        {
            foreach (LifeSimRenderResources Resources in ListResources)
            {
                Resources.Forest.Forget(Chunk);
            }
        }

        public Effect GetForestEffect()
        {
            if (ForestEffect == null)
            {
                ForestEffect = Content.Load<Effect>("Life Sim/Shaders/Foliage").Clone();
            }
            return ForestEffect;
        }

        private void OnDeviceDisposing(object Sender, EventArgs Arguments)
        {
            Dispose();
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }
            IsDisposed = true;
            Device.Disposing -= OnDeviceDisposing;
            ListResources.Remove(this);
            LifeSimRenderResources ActiveResources;
            if (DicActiveResources.TryGetValue(Device, out ActiveResources) && ActiveResources == this)
            {
                DicActiveResources.Remove(Device);
                foreach (LifeSimRenderResources Resources in ListResources)
                {
                    if (Resources.Device == Device)
                    {
                        DicActiveResources.Add(Device, Resources);
                        break;
                    }
                }
            }
            Forest.Dispose();
            ForestBatches.Clear();
            foreach (LifeSimForestModel Model in DicForestModel.Values)
            {
                Model.Dispose();
            }
            foreach (FbxModel Model in DicForestFbxModel.Values)
            {
                Model.Dispose();
            }
            DicForestModel.Clear();
            DicForestFbxModel.Clear();
            foreach (GltfModel Model in DicPlacedModel.Values)
            {
                Model.Dispose();
            }
            foreach (FbxModel Model in DicPlacedFbxModel.Values)
            {
                Model.Dispose();
            }
            foreach (FbxModel Model in DicLandmarkModel.Values)
            {
                Model.Dispose();
            }
            foreach (GltfModel Model in DicWeaponModel.Values)
            {
                Model.Dispose();
            }
            foreach (FbxModel Model in DicWeaponFbxModel.Values)
            {
                Model.Dispose();
            }
            foreach (FbxModel Model in DicMeshTerrainModel.Values)
            {
                Model.Dispose();
            }
            DicMeshTerrainModel.Clear();
            UnreadableMeshTerrainModels.Clear();
            if (BikeModel != null)
            {
                BikeModel.Dispose();
                BikeModel = null;
            }
            DicWeaponModel.Clear();
            DicWeaponFbxModel.Clear();
            DicPlacedModel.Clear();
            DicPlacedFbxModel.Clear();
            DicLandmarkModel.Clear();
            UnreadablePlacedModels.Clear();
            UnreadableLandmarkModels.Clear();
            if (PlacedBoxVertices != null)
            {
                PlacedBoxVertices.Dispose();
                PlacedBoxIndices.Dispose();
                PlacedBoxEffect.Dispose();
            }
            Shadows.Dispose();
            if (ForestEffect != null)
            {
                ForestEffect.Dispose();
                ForestEffect = null;
            }
            if (OwnsContent)
            {
                Content.Dispose();
            }
        }
    }
}
