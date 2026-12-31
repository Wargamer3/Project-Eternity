using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LifeSimRenderResources : IDisposable
    {
        private static readonly Dictionary<GraphicsDevice, LifeSimRenderResources> DicActiveResources;
        private static readonly List<LifeSimRenderResources> ListCachedResources;
        public readonly GraphicsDevice Device;
        private readonly bool OwnsContent;
        private readonly Dictionary<string, Texture2D> DicSurfaceTexture;
        private readonly List<Texture2D> ListFallbackTexture;
        private Effect ForestEffect;
        private bool IsDisposed;
        public readonly ContentManager Content;
        public readonly CharacterShadow Shadows;
        public readonly HouseLightAtlas HouseLight;
        // Made by the first houses drawn, as it needs the model shader.
        private PlacedModelBatch PlacedBatch;
        public readonly GroundMaps GroundMaps;
        public readonly GroundPictures Grounds;
        // The pictures of the currents of the clear streams.
        public readonly PictureArray Currents;
        internal readonly TavernEffects TavernEffects;
        public readonly ForestDraw Forest;
        public readonly LifeSimPassTimings PassTimings;
        public readonly RenderCostFrame Costs;
        public readonly StructureInteriorVisibility InteriorVisibility;
        public readonly ForestModelBatches ForestBatches;
        public readonly Dictionary<string, LifeSimForestModel> DicForestModel;
        public readonly Dictionary<string, FbxModel> DicForestFbxModel;
        public readonly Dictionary<string, LifeSimModel> DicPlacedModel;
        // Grows each time one of them leaves, so that nothing keeps it.
        public int ReleasedModelCount;
        // How many placed models were added since the start, with those released since.
        public int PlacedModelLoads;
        public readonly LeftPlaceModels LeftPlaceModels;
        internal readonly GltfModelImportOptions PlacedModelOptions;
        // The shader every placed model draws with, so the light of the picture is given to it once. Null until the first model.
        private SkinnedBoneEffect PlacedEffect;
        private Texture2D PlacedWhite;
        // The last effect that took the light of the picture, and the span it did in.
        private Effect LitEffect;
        private int LitSpan;
        // Character bodies decode each texture once: every character wearing the same model shares its GPU images.
        public readonly GltfImageCache CharacterImages;
        internal bool LoadedBuildingModelThisFrame;
        internal string PendingBuildingPath;
        internal System.Threading.Tasks.Task<GltfPreparedModel> PendingBuilding;
        public readonly HashSet<string> UnreadablePlacedModels;
        public readonly Dictionary<string, FbxModel> DicLandmarkModel;
        public readonly Dictionary<string, LifeSimModel> DicWeaponModel;
        public readonly Dictionary<string, FbxModel> DicWeaponFbxModel;
        public readonly Dictionary<string, BoundingBox> DicWeaponBoundsByModelPath;
        public readonly Dictionary<string, WeaponHandle> DicWeaponHandleByModelPath;
        public readonly HashSet<string> UnreadableLandmarkModels;
        public readonly Dictionary<string, FbxModel> DicMeshTerrainModel;
        public readonly HashSet<string> UnreadableMeshTerrainModels;
        public LifeSimModel BikeModel;
        public bool BikeUnavailable;
        public VertexBuffer PlacedBoxVertices;
        public IndexBuffer PlacedBoxIndices;
        public BasicEffect PlacedBoxEffect;
        // The span of draws in progress that share the frame lighting, or 0 outside one. LastSharedLightingSpan numbers the spans.
        private int SharedLightingSpan;
        private int LastSharedLightingSpan;
        // What a scene lights the character being drawn with.
        public readonly SceneCharacterLight SceneLight;

        static LifeSimRenderResources()
        {
            DicActiveResources = new Dictionary<GraphicsDevice, LifeSimRenderResources>();
            ListCachedResources = new List<LifeSimRenderResources>();
        }

        private LifeSimRenderResources(GraphicsDevice Device, ContentManager Content, bool OwnsContent)
        {
            this.Device = Device;
            this.Content = Content;
            this.OwnsContent = OwnsContent;
            DicSurfaceTexture = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            ListFallbackTexture = new List<Texture2D>();
            Shadows = new CharacterShadow(Content);
            HouseLight = new HouseLightAtlas();
            GroundMaps = new GroundMaps();
            Grounds = new GroundPictures();
            Currents = new PictureArray(WaterDraw.CurrentSide);
            TavernEffects = new TavernEffects(Content);
            Forest = new ForestDraw(Content);
            PassTimings = new LifeSimPassTimings(Device);
            Costs = new RenderCostFrame();
            SceneLight = new SceneCharacterLight();
            InteriorVisibility = new StructureInteriorVisibility(Device);
            ForestBatches = new ForestModelBatches();
            DicForestModel = new Dictionary<string, LifeSimForestModel>(StringComparer.OrdinalIgnoreCase);
            DicForestFbxModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            DicPlacedModel = new Dictionary<string, LifeSimModel>(StringComparer.OrdinalIgnoreCase);
            LeftPlaceModels = new LeftPlaceModels();
            PlacedModelOptions = new GltfModelImportOptions { UseRigidLighting = true, UseAuthoredLods = true, LoadNormalMaps = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset, SharedImages = new GltfImageCache(Device), ColorProcessing = GltfImage.ColorProcessings.ClearTransparent };
            PlacedModelOptions.PrepareModel = WindowPanes.NumberPanes;
            CharacterImages = new GltfImageCache(Device);
            UnreadablePlacedModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DicLandmarkModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            DicWeaponModel = new Dictionary<string, LifeSimModel>(StringComparer.OrdinalIgnoreCase);
            DicWeaponFbxModel = new Dictionary<string, FbxModel>(StringComparer.OrdinalIgnoreCase);
            DicWeaponBoundsByModelPath = new Dictionary<string, BoundingBox>(StringComparer.OrdinalIgnoreCase);
            DicWeaponHandleByModelPath = new Dictionary<string, WeaponHandle>(StringComparer.OrdinalIgnoreCase);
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
                ListCachedResources.Add(Resources);
                DicActiveResources.Add(Device, Resources);
            }
            return Resources;
        }

        public static LifeSimRenderResources Get(GraphicsDevice Device, ContentManager Content)
        {
            foreach (LifeSimRenderResources CachedResources in ListCachedResources)
            {
                if (CachedResources.Device == Device && CachedResources.Content == Content)
                {
                    return CachedResources;
                }
            }
            LifeSimRenderResources ContentResources = new LifeSimRenderResources(Device, Content, false);
            ListCachedResources.Add(ContentResources);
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
            foreach (LifeSimRenderResources CachedResources in ListCachedResources)
            {
                CachedResources.Forest.Reset();
                CachedResources.ForestBatches.Clear();
            }
        }

        public static void ReleaseResources(GraphicsDevice Device, ContentManager Content)
        {
            foreach (LifeSimRenderResources ResourcesToDispose in ListCachedResources)
            {
                if (ResourcesToDispose.Device == Device && ResourcesToDispose.Content == Content)
                {
                    ResourcesToDispose.Dispose();
                    return;
                }
            }
        }

        public static void ForgetForestChunk(MapInfo Chunk)
        {
            foreach (LifeSimRenderResources CachedResources in ListCachedResources)
            {
                CachedResources.Forest.Forget(Chunk);
            }
        }

        internal Texture2D GetSurfaceTexture(string Name, Color FallbackColor)
        {
            if (!DicSurfaceTexture.TryGetValue(Name, out Texture2D SurfaceTexture))
            {
                SurfaceTexture = TerrainMaterials.LoadTexture(Content, Name);
                if (SurfaceTexture == null)
                {
                    SurfaceTexture = new Texture2D(Device, 1, 1);
                    SurfaceTexture.SetData(new Color[] { FallbackColor });
                    ListFallbackTexture.Add(SurfaceTexture);
                }
                DicSurfaceTexture.Add(Name, SurfaceTexture);
            }
            return SurfaceTexture;
        }

        // Opens a span of draws that all see the same shadows, lamps, dungeon glow and baked light. Each shared model effect then takes
        // those values once in the span instead of once per part.
        public void BeginSharedLighting()
        {
            LastSharedLightingSpan++;
            SharedLightingSpan = LastSharedLightingSpan;
        }

        public void EndSharedLighting()
        {
            SharedLightingSpan = 0;
        }

        // Until HideSceneLight, what is drawn takes the lights of a scene in place of those of the world.
        public void ShowSceneLight(SceneLighting Lighting, Matrix RenderWorld)
        {
            SceneLight.Show(Device, Lighting, RenderWorld);
            RenewSharedLighting();
        }

        public void HideSceneLight()
        {
            SceneLight.Hide();
            RenewSharedLighting();
        }

        // The model effects that already took the frame lighting in this span take it again.
        private void RenewSharedLighting()
        {
            if (SharedLightingSpan != 0)
            {
                BeginSharedLighting();
            }
        }

        // Whether the effect must be given the light of the picture before the next draw: outside of a span it can change between two draws.
        public bool IsLit(Effect MaterialEffect)
        {
            return SharedLightingSpan != 0 && LitSpan == SharedLightingSpan && LitEffect == MaterialEffect;
        }

        public void NoteLit(Effect MaterialEffect)
        {
            LitEffect = MaterialEffect;
            LitSpan = SharedLightingSpan;
        }

        public SkinnedBoneEffect GetPlacedEffect()
        {
            if (PlacedEffect == null)
            {
                PlacedWhite = new Texture2D(Device, 1, 1);
                PlacedWhite.SetData(new Color[] { Color.White });
                PlacedEffect = new SkinnedBoneEffect(Content, Device, PlacedWhite, Vector3.One, 1f, LifeSimModelLighting.ShaderAsset);
            }

            return PlacedEffect;
        }

        public PlacedModelBatch GetPlacedBatch()
        {
            if (PlacedBatch == null)
            {
                PlacedBatch = new PlacedModelBatch(Device, Content);
            }

            return PlacedBatch;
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
            ListCachedResources.Remove(this);
            LifeSimRenderResources ActiveResources;
            if (DicActiveResources.TryGetValue(Device, out ActiveResources) && ActiveResources == this)
            {
                DicActiveResources.Remove(Device);
                foreach (LifeSimRenderResources CachedResources in ListCachedResources)
                {
                    if (CachedResources.Device == Device)
                    {
                        DicActiveResources.Add(Device, CachedResources);
                        break;
                    }
                }
            }
            Forest.Dispose();
            PassTimings.Dispose();
            InteriorVisibility.Dispose();
            SceneLight.Dispose();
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
            LeftPlaceModels.DisposeWaitingModels();
            PlacedModelOptions.SharedImages.Dispose();
            if (PlacedEffect != null)
            {
                PlacedEffect.Dispose();
                PlacedWhite.Dispose();
            }

            CharacterImages.Dispose();
            foreach (FbxModel Model in DicLandmarkModel.Values)
            {
                Model.Dispose();
            }
            foreach (LifeSimModel Model in DicWeaponModel.Values)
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
            DicWeaponBoundsByModelPath.Clear();
            DicWeaponHandleByModelPath.Clear();
            DicPlacedModel.Clear();
            ReleasedModelCount++;
            DicLandmarkModel.Clear();
            UnreadablePlacedModels.Clear();
            UnreadableLandmarkModels.Clear();
            if (PlacedBoxVertices != null)
            {
                PlacedBoxVertices.Dispose();
                PlacedBoxIndices.Dispose();
                PlacedBoxEffect.Dispose();
            }
            TavernEffects.Dispose();
            Shadows.Dispose();
            HouseLight.Dispose();
            if (PlacedBatch != null)
            {
                PlacedBatch.Dispose();
                PlacedBatch = null;
            }

            GroundMaps.Dispose();
            Grounds.Dispose();
            Currents.Dispose();
            if (ForestEffect != null)
            {
                ForestEffect.Dispose();
                ForestEffect = null;
            }
            foreach (Texture2D FallbackTexture in ListFallbackTexture)
            {
                FallbackTexture.Dispose();
            }
            ListFallbackTexture.Clear();
            DicSurfaceTexture.Clear();
            if (OwnsContent)
            {
                Content.Dispose();
            }
        }
    }
}
