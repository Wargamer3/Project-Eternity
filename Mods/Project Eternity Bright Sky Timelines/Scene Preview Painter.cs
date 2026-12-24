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
    /// Shows a scene in the preview of the scene editor as the game does: models made as the game makes them, their cloths and shadows, the light of the map the scene
    /// plays on with its light keys and what lights a character alone, and the map's sky or a dungeon's floor. The map is the one the preview models were
    /// made for. The light of a town is that of the morning its clock starts at. A scene without a map keeps the light the scene editor gives it.
    /// </summary>
    public class ScenePreviewPainter : SceneModelPainter
    {
        private const string PreviewModelsPath = "Bright Sky/Models/";
        private const string PreviewFolder = "/scene/";
        private const string CharacterFolder = "/chara/";
        private const string PreviewMapName = "Map";

        private readonly Dictionary<string, SceneModelLight> DicLightByModelName;
        private readonly EditedSceneLights Lights;
        private readonly ScenePreviewModels Models;

        /// <summary>
        /// The model each name was drawn with last.
        /// </summary>
        private readonly Dictionary<string, ScenePreviewModel> DicModelByName;

        /// <summary>
        /// The model of the shadow each character casts, empty for none, by World Name.
        /// </summary>
        private readonly Dictionary<string, string> DicShadowPathByWorldName;

        /// <summary>
        /// The view of the picture under way.
        /// </summary>
        private Matrix ShownView;

        /// <summary>
        /// The frames of the page shown by each model's last picture: the cloths go on while the story waits for a page.
        /// </summary>
        private double ShownPageFrames;

        /// <summary>
        /// The folder the map was read for, empty before any, and the content its models come from, null before the scene's first model.
        /// </summary>
        private string MapFolder;
        private ContentManager MapContent;

        /// <summary>
        /// Null for a scene without a map.
        /// </summary>
        private ScenePreviewMap Map;

        public ScenePreviewPainter(CinematicPlayback Owner, GraphicsDevice Device)
            : base(Owner, Device)
        {
            DicLightByModelName = new Dictionary<string, SceneModelLight>();
            Lights = new EditedSceneLights();
            Models = new ScenePreviewModels();
            DicModelByName = new Dictionary<string, ScenePreviewModel>();
            DicShadowPathByWorldName = new Dictionary<string, string>();
            ShownView = Matrix.Identity;
            ShownPageFrames = 0d;
            MapFolder = string.Empty;
            MapContent = null;
            Map = null;
        }

        public override Animated3DModel GetWorldModel(ContentManager Content, string ModelPath)
        {
            string GamePath = ModelPath.Replace('\\', '/');
            if (GamePath.IndexOf(BrightSkyContent.ModelsPath, StringComparison.Ordinal) < 0)
            {
                return null;
            }

            MapContent = Content;
            return Models.Load(Device, Content, GamePath);
        }

        /// <summary>
        /// The models are made ready once, no picture changes their textures.
        /// </summary>
        public override void Paint(string ModelName, List<string> ListMaterialName, float StoryFrame, double PageFrames, Dictionary<int, Texture2D> DicTextureByMaterial)
        {
            ShownPageFrames = PageFrames;
        }

        public override SceneLighting GetLighting(string ModelName, SceneLighting GroupLighting, Matrix World, float StoryFrame)
        {
            ReadMap();
            // A model without a size shows nothing, and no direction can be turned into its space.
            if (Map == null || World.Determinant() == 0f)
            {
                return GroupLighting;
            }

            // The model has its pose by now: it is about to be drawn.
            ScenePreviewModel ShownModel = FindModel(ModelName);
            if (ShownModel != null)
            {
                ShownModel.ShowDepth();
                ShownModel.FaceCamera(World, ShownView);
            }

            int Frame = Owner.Frame;
            DungeonLighting Lighting = GetMapLighting(Frame);
            Vector3 Ambient = Lighting.Ambient + Lights.GetAddedLight(ModelName, GetOwnLight(ModelName), Frame);

            SceneModelLight ModelLight;
            if (!DicLightByModelName.TryGetValue(ModelName, out ModelLight))
            {
                ModelLight = new SceneModelLight();
                DicLightByModelName.Add(ModelName, ModelLight);
            }

            ModelLight.SetLighting(Lighting, Ambient, World);
            return ModelLight.DrawnLighting;
        }

        /// <summary>
        /// The game's own distance: a camera set against a wall does not show it.
        /// </summary>
        public override float GetNearPlane(float NearPlane)
        {
            ReadMap();
            if (Map == null)
            {
                return NearPlane;
            }

            if (Map.IsDungeonFloor)
            {
                return DungeonCamera.NearPlane;
            }

            return DungeonCamera.TownNearPlane;
        }

        /// <summary>
        /// The game's own distance: the sky of Yellow Drops stands beyond that of the scene editor.
        /// </summary>
        public override float GetFarPlane(float FarPlane)
        {
            ReadMap();
            if (Map == null)
            {
                return FarPlane;
            }

            return DungeonCamera.FarPlane;
        }

        /// <summary>
        /// The game draws its characters over the shadows, those that cast none too: only the map takes them.
        /// </summary>
        public override bool AddShadow(string ModelName, Animated3DModel Model, Matrix World, float StoryFrame)
        {
            int Frame = Owner.Frame;
            ScenePreviewModel ShownModel = Models.Find(Model);
            if (Map == null || ShownModel == null || !IsCharacter(ModelName))
            {
                return false;
            }

            string ShadowPath = GetShadowPath(ModelName);
            Vector3 Direction = Map.GetShadowDirection(GetMapLighting(Frame));
            if (World.Determinant() == 0f || IsShadowOff(ModelName, Frame) || ShadowPath.Length == 0 || Direction == Vector3.Zero)
            {
                return true;
            }

            ShownModel.AddShadow(Map.Shadows, ShadowPath, World, Direction);
            return true;
        }

        public override void DrawShadows(Matrix View, Matrix Projection, float StoryFrame)
        {
            if (Map != null)
            {
                Map.DrawCharacterShadows(View, Projection);
            }
        }

        public override void DrawForeground(AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, float StoryFrame)
        {
            int Frame = Owner.Frame;
            if (Map == null || IsMapHidden(Frame))
            {
                return;
            }

            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                if (WorldModel.Name == PreviewMapName)
                {
                    Map.DrawMapShadows(WorldModel.PreviewModelPath, GetMapLighting(Frame), View, Projection);
                    return;
                }
            }
        }

        public override void DrawBackground(AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, float StoryFrame)
        {
            ShownView = View;
            ReadMap();
            if (Map == null)
            {
                return;
            }

            Map.DrawBackground();
            Map.Shadows.Begin();
            int Frame = Owner.Frame;
            if (!IsMapHidden(Frame))
            {
                Map.Draw(GetMapLighting(Frame), HasMapModel(), ModelEffect, View, Projection, StoryFrame);
            }
        }

        public override void DrawOverModel(string ModelName, Animated3DModel Model, Dictionary<int, ModelMaterialSample> DicMaterialSample, AlphaTestEffect ModelEffect, Matrix View,
            Matrix Projection, Matrix World, float Opacity, float StoryFrame)
        {
            ScenePreviewModel ShownModel = Models.Find(Model);
            SceneModelLight ModelLight;
            if (ShownModel == null || World.Determinant() == 0f || !DicLightByModelName.TryGetValue(ModelName, out ModelLight))
            {
                return;
            }

            DicModelByName[ModelName] = ShownModel;
            ShownModel.StepCloths(World, Map.Wind, StoryFrame + ShownPageFrames);
            ShownModel.DrawOver(ModelLight, DicMaterialSample, ModelEffect, View, Projection, World, Opacity);
        }

        public override void Dispose()
        {
            DicLightByModelName.Clear();
            DicModelByName.Clear();
            Models.Keep();
            if (Map != null)
            {
                Map.Keep();
                Map = null;
            }
        }

        /// <summary>
        /// The preview's model of that name: the one drawn last or, before its first picture, the one made from its file.
        /// </summary>
        private ScenePreviewModel FindModel(string ModelName)
        {
            ScenePreviewModel ShownModel;
            if (DicModelByName.TryGetValue(ModelName, out ShownModel))
            {
                return ShownModel;
            }

            List<SceneWorldModel> ListWorldModel = Owner.PlayingRoute.ListWorldModel;
            for (int W = 0; W < ListWorldModel.Count; ++W)
            {
                if (ListWorldModel[W].Name != ModelName)
                {
                    continue;
                }

                int Index = 0;
                for (int E = 0; E < W; ++E)
                {
                    if (ListWorldModel[E].PreviewModelPath == ListWorldModel[W].PreviewModelPath)
                    {
                        ++Index;
                    }
                }

                return Models.Find(ListWorldModel[W].PreviewModelPath, Index);
            }

            return null;
        }

        /// <summary>
        /// The lights of the map on that frame of the scene, its light keys on them. The story's frames also count the time of the dialogue pages, which
        /// the scene's keys do not.
        /// </summary>
        private DungeonLighting GetMapLighting(int Frame)
        {
            Lights.ReadCues(Owner.PlayingRoute.ListLight);
            return Lights.GetLighting(Map.Lighting, Frame);
        }

        /// <summary>
        /// Reads the scene's map when it is not the one read before.
        /// </summary>
        private void ReadMap()
        {
            string NewMapFolder = FindMapFolder();
            if (NewMapFolder == MapFolder || MapContent == null)
            {
                return;
            }

            if (Map != null)
            {
                Map.Keep();
                Map = null;
            }

            MapFolder = NewMapFolder;
            DicLightByModelName.Clear();
            DicModelByName.Clear();
            if (MapFolder.Length == 0)
            {
                return;
            }

            Map = ScenePreviewMap.Load(Device, MapContent, MapFolder);
            if (Map.Lighting == null)
            {
                Map.Keep();
                Map = null;
            }
        }

        /// <summary>
        /// The folder of the map a scene's preview models were made for, from the one that shows the map when there is one: gedit/s13 for
        /// Bright Sky/Models/gedit/s13/scene/Map.glb, or for a character of Bright Sky/Models/gedit/s13/chara. Empty when none was made for a map.
        /// </summary>
        private string FindMapFolder()
        {
            string FoundFolder = string.Empty;
            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                string PreviewPath = WorldModel.PreviewModelPath.Replace('\\', '/');
                if (!PreviewPath.StartsWith(PreviewModelsPath, StringComparison.Ordinal))
                {
                    continue;
                }

                int FolderEnd = PreviewPath.LastIndexOf(PreviewFolder, StringComparison.Ordinal);
                if (FolderEnd > PreviewModelsPath.Length)
                {
                    string Folder = PreviewPath.Substring(PreviewModelsPath.Length, FolderEnd - PreviewModelsPath.Length);
                    if (PreviewPath.Substring(FolderEnd + PreviewFolder.Length).StartsWith(PreviewMapName, StringComparison.Ordinal))
                    {
                        return Folder;
                    }

                    if (FoundFolder.Length == 0)
                    {
                        FoundFolder = Folder;
                    }
                }
                else if (FoundFolder.Length == 0)
                {
                    FoundFolder = GetFloorFolder(PreviewPath);
                }
            }

            return FoundFolder;
        }

        /// <summary>
        /// The folder of a character that plays on a dungeon's floor, or an empty text.
        /// </summary>
        private static string GetFloorFolder(string PreviewPath)
        {
            int FolderEnd = PreviewPath.LastIndexOf(CharacterFolder, StringComparison.Ordinal);
            if (FolderEnd <= PreviewModelsPath.Length)
            {
                return string.Empty;
            }

            string Folder = PreviewPath.Substring(PreviewModelsPath.Length, FolderEnd - PreviewModelsPath.Length);
            if (ScenePreviewFloor.HasFloor(Folder))
            {
                return Folder;
            }

            return string.Empty;
        }

        /// <summary>
        /// Whether the scene has a model that shows the map.
        /// </summary>
        private bool HasMapModel()
        {
            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                if (WorldModel.Name == PreviewMapName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether a shadow cue leaves out the shadow of the model on that frame.
        /// </summary>
        private bool IsShadowOff(string ModelName, int Frame)
        {
            SceneShadow ActiveCue = null;
            foreach (SceneShadow ShadowCue in Owner.PlayingRoute.ListShadow)
            {
                if (ShadowCue.ModelName == ModelName && ShadowCue.Frame <= Frame && (ActiveCue == null || ShadowCue.Frame >= ActiveCue.Frame))
                {
                    ActiveCue = ShadowCue;
                }
            }

            return ActiveCue != null && !ActiveCue.Enabled;
        }

        /// <summary>
        /// Whether the game lends a character for the model, not the map or a part of it.
        /// </summary>
        private bool IsCharacter(string ModelName)
        {
            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                if (WorldModel.Name == ModelName)
                {
                    return WorldModel.WorldName.Length > 0 && !WorldModel.WorldName.StartsWith(EditedScenePart.NameStart, StringComparison.Ordinal);
                }
            }

            return false;
        }

        private string GetShadowPath(string ModelName)
        {
            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                if (WorldModel.Name != ModelName)
                {
                    continue;
                }

                string ShadowPath;
                if (!DicShadowPathByWorldName.TryGetValue(WorldModel.WorldName, out ShadowPath))
                {
                    ShadowPath = SceneCharacterDefinitions.GetShadowPath(WorldModel.WorldName);
                    DicShadowPathByWorldName.Add(WorldModel.WorldName, ShadowPath);
                }

                return ShadowPath;
            }

            return string.Empty;
        }

        /// <summary>
        /// Whether the scene leaves the map out on that frame, its sky with it.
        /// </summary>
        private bool IsMapHidden(int Frame)
        {
            bool IsHidden = false;
            int LastFrame = -1;
            foreach (SceneOpacity ActiveCue in Owner.PlayingRoute.ListOpacity)
            {
                if (ActiveCue.ObjectName == PreviewMapName && ActiveCue.Material.Length == 0 && ActiveCue.Frame <= Frame && ActiveCue.Frame >= LastFrame)
                {
                    IsHidden = ActiveCue.Percent <= 0;
                    LastFrame = ActiveCue.Frame;
                }
            }

            return IsHidden;
        }

        /// <summary>
        /// The light the World Name of a character adds to it alone.
        /// </summary>
        private Vector3 GetOwnLight(string ModelName)
        {
            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                if (WorldModel.Name == ModelName)
                {
                    string WorldName = WorldModel.WorldName;
                    return EditedSceneCharacter.TakeLight(ref WorldName);
                }
            }

            return Vector3.Zero;
        }
    }
}
