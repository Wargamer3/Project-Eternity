using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Shows a scene of Dark Cloud 2 in the preview of the scene editor: the models made for it in Bright Sky 2/Models/scene, in the light and under the sky of its
    /// map (StoryPreviewMap).
    /// </summary>
    public class StoryPreviewPainter : SceneModelPainter
    {
        private const string PreviewFolder = "Bright Sky 2/Models/scene/";

        /// <summary>
        /// The editor loads its preview again after many of its changes: what the preview closed last showed is kept for the next one.
        /// </summary>
        private static readonly List<StoryPreviewModel> ListKeptModel = new List<StoryPreviewModel>();
        private static StoryPreviewMap KeptMap = null;

        private readonly List<StoryPreviewModel> ListShownModel;
        private readonly Dictionary<string, SceneModelLight> DicLightByModelName;

        /// <summary>
        /// Null for a scene without a map.
        /// </summary>
        private StoryPreviewMap Map;

        public StoryPreviewPainter(CinematicPlayback Owner, GraphicsDevice Device)
            : base(Owner, Device)
        {
            ListShownModel = new List<StoryPreviewModel>();
            DicLightByModelName = new Dictionary<string, SceneModelLight>();
            Map = null;
        }

        public override Animated3DModel GetWorldModel(ContentManager Content, string ModelPath)
        {
            string GamePath = ModelPath.Replace('\\', '/');
            if (GamePath.IndexOf(PreviewFolder, StringComparison.Ordinal) < 0)
            {
                return null;
            }

            if (StoryPreviewMap.IsMap(GamePath))
            {
                LoadMap(Content, GamePath);
            }

            StoryPreviewModel ShownModel = TakeKeptModel(GamePath);
            if (ShownModel == null)
            {
                ShownModel = new StoryPreviewModel(Device, Content, GamePath);
            }

            ListShownModel.Add(ShownModel);
            return ShownModel.Model;
        }

        private void LoadMap(ContentManager Content, string MapPath)
        {
            if (KeptMap != null && KeptMap.IsFor(Device, MapPath))
            {
                Map = KeptMap;
                KeptMap = null;
                return;
            }

            Map = new StoryPreviewMap(Device, Content, MapPath);
        }

        private StoryPreviewModel TakeKeptModel(string ModelPath)
        {
            for (int K = 0; K < ListKeptModel.Count; ++K)
            {
                StoryPreviewModel KeptModel = ListKeptModel[K];
                if (KeptModel.IsFor(Device, ModelPath))
                {
                    ListKeptModel.RemoveAt(K);
                    return KeptModel;
                }
            }

            return null;
        }

        public override void Paint(string ModelName, List<string> ListMaterialName, float StoryFrame, double PageFrames, Dictionary<int, Texture2D> DicTextureByMaterial)
        {
        }

        public override SceneLighting GetLighting(string ModelName, SceneLighting GroupLighting, Matrix World, float StoryFrame)
        {
            if (Map == null || World.Determinant() == 0f)
            {
                return GroupLighting;
            }

            if (IsMapModel(ModelName))
            {
                return Map.MapLighting;
            }

            SceneModelLight ModelLight;
            if (!DicLightByModelName.TryGetValue(ModelName, out ModelLight))
            {
                ModelLight = new SceneModelLight();
                DicLightByModelName.Add(ModelName, ModelLight);
            }

            ModelLight.SetLighting(Map.CharacterLighting, Map.CharacterLighting.Ambient, World);
            return ModelLight.DrawnLighting;
        }

        private bool IsMapModel(string ModelName)
        {
            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                if (WorldModel.Name == ModelName)
                {
                    return StoryPreviewMap.IsMap(WorldModel.PreviewModelPath);
                }
            }

            return false;
        }

        public override float GetNearPlane(float NearPlane)
        {
            if (Map == null)
            {
                return NearPlane;
            }

            return GridFloorCamera.TownNearPlane;
        }

        public override void DrawBackground(AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, float StoryFrame)
        {
            if (Map != null)
            {
                Map.DrawSky(ModelEffect, View, Projection);
            }
        }

        /// <summary>
        /// Keeps what this preview showed in place of what was kept before.
        /// </summary>
        public override void Dispose()
        {
            DicLightByModelName.Clear();
            if (ListShownModel.Count == 0)
            {
                return;
            }

            foreach (StoryPreviewModel UnusedModel in ListKeptModel)
            {
                UnusedModel.Model.Dispose();
            }

            ListKeptModel.Clear();
            ListKeptModel.AddRange(ListShownModel);
            ListShownModel.Clear();
            if (KeptMap != null)
            {
                KeptMap.Dispose();
            }

            KeptMap = Map;
            Map = null;
        }
    }
}
