using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the opening's scenes share: the device and the effects they draw with, the script, the camera and the sounds, and the models and
    /// pictures loaded so far.
    /// </summary>
    public class OpeningStage
    {
        /// <summary>
        /// MGEndDrawShadow's 52 of 128, taken from what a shadow falls on.
        /// </summary>
        private const float ShadowKeptColor = 0.59375f;
        private const float FullAlpha = 128f;
        private const float FootShadowTurn = 89f;
        private const float FootShadowHeight = 0.05f;
        private const float FootShadowFade = 10f;

        public readonly GraphicsDevice Device;
        public readonly BrightSkyInterface Interface;
        public readonly AlphaTestEffect ModelEffect;
        public readonly BillboardSprite Billboard;
        public readonly DungeonFireEffect FireEffect;
        public readonly DungeonShadows Shadows;
        public readonly OpeningFrame Frame;
        public readonly OpeningScript Script;
        public readonly OpeningCamera Camera;
        public readonly OpeningSounds Sounds;
        public readonly Random Randomizer;
        public readonly List<string> ListLoadError;
        public GameTime LastGameTime;

        /// <summary>
        /// The view and the projection of the frame being drawn.
        /// </summary>
        public Matrix View;
        public Matrix Projection;
        public DungeonLighting Lighting;

        private readonly ContentManager Content;
        private readonly DungeonDefinition Definition;
        private readonly Dictionary<string, CharacterModel> DicModelByPath;
        private readonly Dictionary<string, ShadowMesh> DicShadowMeshByPath;
        private readonly OpeningModelLoader ModelLoader;
        private readonly Dictionary<CharacterModel, Dictionary<int, Texture2D>> DicPlateTextureByModel;
        private readonly List<OpeningPlate> ListPlate;

        public OpeningStage(GraphicsDevice Device, ContentManager Content, BrightSkyInterface Interface, DungeonDefinition Definition, OpeningScript Script,
            OpeningSounds Sounds, Random Randomizer, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Content = Content;
            this.Interface = Interface;
            this.Definition = Definition;
            this.Script = Script;
            this.Sounds = Sounds;
            this.Randomizer = Randomizer;
            this.ListLoadError = ListLoadError;
            ModelEffect = new AlphaTestEffect(Device);
            Billboard = new BillboardSprite(Device);
            FireEffect = new DungeonFireEffect(Device, new DungeonFireAnimation(Randomizer), ListLoadError);
            Shadows = new DungeonShadows(Device, ShadowKeptColor);
            Frame = new OpeningFrame(Device);
            Camera = new OpeningCamera();
            LastGameTime = new GameTime();
            View = Matrix.Identity;
            Projection = Matrix.Identity;
            Lighting = new DungeonLighting();
            DicModelByPath = new Dictionary<string, CharacterModel>();
            DicShadowMeshByPath = new Dictionary<string, ShadowMesh>();
            ModelLoader = new OpeningModelLoader(Device, Content);
            DicPlateTextureByModel = new Dictionary<CharacterModel, Dictionary<int, Texture2D>>();
            ListPlate = new List<OpeningPlate>();
        }

        /// <summary>
        /// The camera's step, the clock of the script and of the faces.
        /// </summary>
        public float FrameStep
        {
            get
            {
                return Script.CameraStep;
            }
        }

        /// <summary>
        /// Has a camera pack read in the background, for GetCameraPack to find it ready.
        /// </summary>
        public void RequestCameraPack(string PackPath)
        {
            if (PackPath.Length > 0 && File.Exists(PackPath))
            {
                ModelLoader.RequestCamera(PackPath);
            }
        }

        public OpeningCameraPack GetCameraPack(string PackPath)
        {
            if (PackPath.Length == 0 || !File.Exists(PackPath))
            {
                ListLoadError.Add("Missing camera " + PackPath);
                return null;
            }

            OpeningCameraPack LoadedPack = ModelLoader.GetCamera(PackPath);
            if (LoadedPack == null)
            {
                LoadedPack = new OpeningCameraPack(PackPath);
            }

            return LoadedPack;
        }

        public bool HasModel(string ModelPath)
        {
            return DicModelByPath.ContainsKey(ModelPath);
        }

        /// <summary>
        /// Has a model made in the background, for GetModel to find it ready.
        /// </summary>
        public void RequestModel(string ModelPath)
        {
            if (!HasModel(ModelPath) && ModelPath.Length > 0 && File.Exists(ModelPath))
            {
                ModelLoader.Request(ModelPath);
            }
        }

        /// <summary>
        /// The model of a file, loaded the first time; null for a missing one, which is reported.
        /// </summary>
        public CharacterModel GetModel(string ModelPath)
        {
            CharacterModel LoadedModel;
            if (DicModelByPath.TryGetValue(ModelPath, out LoadedModel))
            {
                return LoadedModel;
            }

            if (ModelPath.Length == 0 || !File.Exists(ModelPath))
            {
                ListLoadError.Add("Missing model " + ModelPath);
                LoadedModel = null;
            }
            else
            {
                LoadedModel = ModelLoader.Take(ModelPath);
                if (LoadedModel == null)
                {
                    LoadedModel = new CharacterModel(Device, Content, ModelPath, OpeningContent.IsBlendAdded(ModelPath));
                }
            }

            DicModelByPath.Add(ModelPath, LoadedModel);
            return LoadedModel;
        }

        /// <summary>
        /// Frees every model but those of a list: a scene's own go when the next one has been set up.
        /// </summary>
        public void ReleaseModels(HashSet<string> SetKeptPath)
        {
            ModelLoader.KeepOnly(SetKeptPath);
            List<string> ListFreedPath = new List<string>();
            foreach (string ModelPath in DicModelByPath.Keys)
            {
                if (!SetKeptPath.Contains(ModelPath))
                {
                    ListFreedPath.Add(ModelPath);
                }
            }

            foreach (string ModelPath in ListFreedPath)
            {
                CharacterModel FreedModel = DicModelByPath[ModelPath];
                DicModelByPath.Remove(ModelPath);
                DicShadowMeshByPath.Remove(ModelPath);
                if (FreedModel != null)
                {
                    DicPlateTextureByModel.Remove(FreedModel);
                    FreedModel.Dispose();
                }
            }
        }

        public void Release()
        {
            ModelLoader.Release();
            ReleaseModels(new HashSet<string>());
            ReleasePlates();
            Frame.Release();
            Sounds.Release();
        }

        /// <summary>
        /// The models of the character a cfg makes, its own and its shadow's, for the ones to load ahead.
        /// </summary>
        public void AddActorPaths(string PackPath, string ConfigName, List<string> ListPath)
        {
            DungeonEventModel ActorDefinition = Definition.GetEventModel(PackPath, ConfigName);
            if (ActorDefinition == null)
            {
                return;
            }

            ListPath.Add(BrightSkyContent.GetPackedModelPath(PackPath, ActorDefinition.ModelName));
            if (ActorDefinition.ShadowModelName.Length > 0)
            {
                ListPath.Add(BrightSkyContent.GetPackedModelPath(PackPath, ActorDefinition.ShadowModelName));
            }
        }

        /// <summary>
        /// A character from its pack's cfg, answering to an object of the script, its first motion at StartFrame. Null when the import lacks it.
        /// </summary>
        public OpeningActor CreateActor(string PackPath, string ConfigName, int ObjectIndex, float StartFrame)
        {
            DungeonEventModel ActorDefinition = Definition.GetEventModel(PackPath, ConfigName);
            if (ActorDefinition == null)
            {
                ListLoadError.Add("Missing character " + PackPath + " " + ConfigName);
                return null;
            }

            ShadowMesh Mesh;
            CharacterModel ShadowModel = GetShadowModel(ActorDefinition, out Mesh);
            DungeonEventCharacter NewCharacter = new DungeonEventCharacter(ActorDefinition,
                GetModel(BrightSkyContent.GetPackedModelPath(PackPath, ActorDefinition.ModelName)));
            NewCharacter.SetFrame(StartFrame);
            return new OpeningActor(NewCharacter, Script.ArrayObject[ObjectIndex], ShadowModel, Mesh);
        }

        /// <summary>
        /// A cfg of motions loaded onto a character already made (LoadPackData2), which the script numbers from its KEY_START.
        /// </summary>
        public void AddMotionSet(OpeningActor Actor, string PackPath, string ConfigName)
        {
            DungeonEventModel SetDefinition = Definition.GetEventModel(PackPath, ConfigName);
            if (SetDefinition == null)
            {
                ListLoadError.Add("Missing motions " + PackPath + " " + ConfigName);
                return;
            }

            ShadowMesh Mesh;
            CharacterModel ShadowModel = GetShadowModel(SetDefinition, out Mesh);
            Actor.AddMotionSet(SetDefinition, GetModel(BrightSkyContent.GetPackedModelPath(PackPath, SetDefinition.ModelName)), ShadowModel, Mesh);
        }

        /// <summary>
        /// The texture animations of the first of a character's cfgs that has any, painted on each of the models it plays its motions on. Null
        /// without any.
        /// </summary>
        public OpeningTextureAnimation CreateTextureAnimation(string PackPath, List<string> ListConfigName)
        {
            DungeonEventModel AnimatedDefinition = null;
            List<CharacterModel> ListWearer = new List<CharacterModel>();
            foreach (string ConfigName in ListConfigName)
            {
                DungeonEventModel ActiveDefinition = Definition.GetEventModel(PackPath, ConfigName);
                if (ActiveDefinition == null)
                {
                    continue;
                }

                CharacterModel Wearer = GetModel(BrightSkyContent.GetPackedModelPath(PackPath, ActiveDefinition.ModelName));
                if (Wearer != null)
                {
                    ListWearer.Add(Wearer);
                }

                if (AnimatedDefinition == null && ActiveDefinition.ListTextureGroup.Count > 0)
                {
                    AnimatedDefinition = ActiveDefinition;
                }
            }

            if (AnimatedDefinition == null)
            {
                return null;
            }

            return new OpeningTextureAnimation(Device, AnimatedDefinition, ListWearer, ListLoadError);
        }

        public ShadowMesh GetShadowMesh(string ShadowPath)
        {
            ShadowMesh Mesh;
            if (!DicShadowMeshByPath.TryGetValue(ShadowPath, out Mesh))
            {
                Mesh = new ShadowMesh(ShadowPath);
                DicShadowMeshByPath.Add(ShadowPath, Mesh);
            }

            return Mesh;
        }

        /// <summary>
        /// A picture of a scene's packs for the 2D drawing.
        /// </summary>
        public Texture2D GetSheet(string Prefix, string PictureName)
        {
            return Interface.GetCharacterSheet(Device, OpeningContent.PictureFolderName + Prefix + PictureName, ListLoadError);
        }

        /// <summary>
        /// A picture the scene pastes parts of another on. Null when either is missing, which is reported.
        /// </summary>
        public OpeningPlate CreatePlate(string Prefix, string PictureName, string StripName)
        {
            MonsterPicture BasePicture = MonsterPicture.Load(Device, OpeningContent.GetPicturePath(Prefix, PictureName));
            MonsterPicture StripPicture = MonsterPicture.Load(Device, OpeningContent.GetPicturePath(Prefix, StripName));
            if (BasePicture == null || StripPicture == null)
            {
                ListLoadError.Add("Missing picture " + Prefix + PictureName + " or " + StripName);
                return null;
            }

            OpeningPlate NewPlate = new OpeningPlate(PictureName, BasePicture, StripPicture);
            ListPlate.Add(NewPlate);
            return NewPlate;
        }

        public void ReleasePlates()
        {
            foreach (CharacterModel ActiveModel in DicPlateTextureByModel.Keys)
            {
                ActiveModel.SetMaterialTextures(null);
            }

            DicPlateTextureByModel.Clear();
            foreach (OpeningPlate ActivePlate in ListPlate)
            {
                ActivePlate.Release();
            }

            ListPlate.Clear();
        }

        /// <summary>
        /// The model wears the plate wherever it wears the picture of its name.
        /// </summary>
        public void WearPlate(CharacterModel WearingModel, OpeningPlate Plate)
        {
            if (WearingModel == null || Plate == null)
            {
                return;
            }

            List<int> ListMaterial = WearingModel.GetPictureMaterials(Plate.PictureName);
            if (ListMaterial.Count == 0)
            {
                return;
            }

            Dictionary<int, Texture2D> DicTexture;
            if (!DicPlateTextureByModel.TryGetValue(WearingModel, out DicTexture))
            {
                DicTexture = new Dictionary<int, Texture2D>();
                DicPlateTextureByModel.Add(WearingModel, DicTexture);
            }

            foreach (int MaterialIndex in ListMaterial)
            {
                DicTexture[MaterialIndex] = Plate.GetTexture(Device);
            }

            WearingModel.SetMaterialTextures(DicTexture);
        }

        public void WearPlate(List<OpeningModelPlace> ListPlace, OpeningPlate Plate)
        {
            foreach (OpeningModelPlace ActivePlace in ListPlace)
            {
                WearPlate(GetModel(ActivePlace.ModelPath), Plate);
            }
        }

        /// <summary>
        /// The device as the models are drawn with it, after sprites or billboards changed it.
        /// </summary>
        public void PrepareDevice()
        {
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
        }

        /// <summary>
        /// The cfg's fog for what is drawn next, ending at FogFar; none without a cfg.
        /// </summary>
        public void ApplyFog(OpeningConfig Config, float FogFar)
        {
            float LinearStart;
            float LinearEnd;
            if (Config == null || !Config.HasFog
                || !DungeonPartSet.GetLinearFog(Config.FogNear, FogFar, Config.FogNearAmount, Config.FogFarAmount, out LinearStart, out LinearEnd))
            {
                ModelEffect.FogEnabled = false;
                return;
            }

            ModelEffect.FogEnabled = true;
            ModelEffect.FogStart = LinearStart;
            ModelEffect.FogEnd = LinearEnd;
            ModelEffect.FogColor = Config.FogColor;
        }

        /// <summary>
        /// A model standing at a place under a light, as its last Pose left it. Alpha is the ambient's fourth value, 128 opaque.
        /// </summary>
        public void DrawModel(CharacterModel DrawnModel, Matrix World, Vector3 Ambient, float Alpha)
        {
            if (DrawnModel == null || Alpha <= 0f)
            {
                return;
            }

            DrawnModel.SetLighting(Lighting, Ambient, World);
            DrawnModel.Draw(Device, LastGameTime, ModelEffect, View, Projection, World, MathHelper.Min(Alpha / FullAlpha, 1f));
            DrawnModel.SetUnlit();
        }

        /// <summary>
        /// A piece of scenery with its frames' turns.
        /// </summary>
        public void DrawPlace(OpeningModelPlace Place, Vector3 Ambient, float Alpha)
        {
            if (!Place.IsShown)
            {
                return;
            }

            CharacterModel PlaceModel = GetModel(Place.ModelPath);
            if (PlaceModel == null)
            {
                return;
            }

            foreach (OpeningNodeTurn ActiveTurn in Place.ListTurn)
            {
                PlaceModel.SetNodeTurn(PlaceModel.FindNodeName(ActiveTurn.NodeName), ActiveTurn.Radians);
            }

            if (Place.ListHiddenNode.Count > 0)
            {
                PlaceModel.SetHiddenNodes(Place.ListHiddenNode);
            }

            DrawModel(PlaceModel, Place.World, Ambient, Alpha);
            if (Place.ListHiddenNode.Count > 0)
            {
                PlaceModel.ShowAllNodes();
            }

            foreach (OpeningNodeTurn ActiveTurn in Place.ListTurn)
            {
                PlaceModel.ClearNodeTurn(PlaceModel.FindNodeName(ActiveTurn.NodeName));
            }
        }

        public void DrawActor(OpeningActor Actor)
        {
            if (Actor == null)
            {
                return;
            }

            Actor.Character.Draw(Device, LastGameTime, ModelEffect, View, Projection, Lighting);
        }

        /// <summary>
        /// The round shadow under a foot (DrawShadow with ashikage.mds), fading as the foot lifts and never past Limit.
        /// </summary>
        public void DrawFootShadow(CharacterModel FootShadowModel, Vector3 Foot, float Heading, float FullShade, float Limit)
        {
            float Shade = MathHelper.Min(FullShade - FootShadowFade * Foot.Y, Limit);
            Matrix World = Matrix.CreateRotationX(MathHelper.ToRadians(FootShadowTurn)) * Matrix.CreateRotationY(Heading)
                * Matrix.CreateTranslation(Foot.X, FootShadowHeight, Foot.Z);
            DrawModel(FootShadowModel, World, Vector3.Zero, Shade);
        }

        private CharacterModel GetShadowModel(DungeonEventModel CastingDefinition, out ShadowMesh Mesh)
        {
            Mesh = null;
            if (CastingDefinition.ShadowModelName.Length == 0)
            {
                return null;
            }

            string ShadowPath = BrightSkyContent.GetPackedModelPath(CastingDefinition.PackPath, CastingDefinition.ShadowModelName);
            CharacterModel ShadowModel = GetModel(ShadowPath);
            if (ShadowModel != null)
            {
                Mesh = GetShadowMesh(ShadowPath);
            }

            return ShadowModel;
        }
    }
}
