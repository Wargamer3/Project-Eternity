using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A scene of the attract movie (title/title.cpp and the MotionProcess of title/rushmovi.cpp): its maps, up to nine characters that stand on the
    /// frames chr_a to chr_i of its cameras, the weapon in a hand, their shadows, its fires, then the blur of what is far.
    /// </summary>
    public class AttractScene : OpeningActorScene
    {
        protected const int ActorCount = 9;
        protected const float FullAlpha = 128f;
        private const float FirePlaceScale = 10f;
        private const string ActorFramePrefix = "chr_";
        private const string WeaponFrame = "weapon";
        private const float BlurAlpha = 32f;
        private const int BlurLevel = 2;

        /// <summary>
        /// Dran's scene hangs its characters from the camera's frames with their whole turn, all of them in its first shot and him alone in its second.
        /// </summary>
        private const int HungCamera = 16;
        private const int DranCamera = 17;

        /// <summary>
        /// The wind of each scene, on its first character, the second in Dran's and the first three in Goro's.
        /// </summary>
        private static readonly float[] ArrayWindVelocity = { 1.3f, 0.4f, 0.4f, 0.4f, 0f, 0.4f, 0.4f, 0.4f, 0.4f, 0.3f };
        private static readonly Vector3 CastleWindDirection = new Vector3(0.2f, 0f, -0.2f);
        private static readonly Vector3 WindDirection = new Vector3(-0.2f, 0f, 0.2f);
        private const int LastGoroWindActor = 2;

        protected readonly AttractSetup Setup;
        protected readonly OpeningConfig Config;
        protected readonly string PackPath;
        private readonly OpeningCameraPack[] ArrayCamera;
        private readonly OpeningTextureAnimation[] ArrayTextures;
        private readonly List<DungeonFirePoint> ListFire;
        private int CameraIndex;
        private int LastCameraNumber;

        public AttractScene(OpeningStage Stage, AttractSetup Setup)
            : base(Stage)
        {
            this.Setup = Setup;
            PackPath = OpeningContent.GetAttractPackPath(Setup.SceneNumber);
            Config = new OpeningConfig(File.ReadAllBytes(BrightSkyContent.DataPath + OpeningContent.GetAttractConfigPath(Setup.SceneNumber)));
            ArrayCamera = new OpeningCameraPack[Setup.ArrayCameraName.Length];
            ArrayTextures = new OpeningTextureAnimation[ActorCount];
            ListFire = new List<DungeonFirePoint>();
            CameraIndex = -1;
            LastCameraNumber = OpeningScript.NoCamera;
            Vector3 SceneWindDirection = WindDirection;
            if (Setup.SceneNumber == AttractScenery.CastleScene)
            {
                SceneWindDirection = CastleWindDirection;
            }

            Wind.Set(SceneWindDirection, ArrayWindVelocity[Setup.SceneNumber]);
        }

        public override Color BackgroundColor
        {
            get
            {
                return Config.BackgroundColor;
            }
        }

        /// <summary>
        /// Whether a camera of the scene plays: none does until the first tick its cover lets it move.
        /// </summary>
        public bool HasCamera
        {
            get
            {
                return CameraIndex >= 0;
            }
        }

        public static AttractScene Create(OpeningStage Stage, int SceneNumber)
        {
            AttractSetup NewSetup = AttractScenery.Create(SceneNumber);
            switch (SceneNumber)
            {
                case AttractScenery.CastleScene:
                    return new AttractCastleScene(Stage, NewSetup);

                case AttractScenery.CaveScene:
                    return new AttractCaveScene(Stage, NewSetup);

                case AttractScenery.VillageScene:
                    return new AttractVillageScene(Stage, NewSetup);

                case AttractScenery.HouseScene:
                    return new AttractHouseScene(Stage, NewSetup);

                case AttractScenery.RockScene:
                    return new AttractRockScene(Stage, NewSetup);

                case AttractScenery.ShipScene:
                    return new AttractShipScene(Stage, NewSetup);
            }

            return new AttractScene(Stage, NewSetup);
        }

        public override void AddModelPaths(int SceneNumber, List<string> ListPath)
        {
            foreach (OpeningModelPlace ActivePlace in Setup.ListPlace)
            {
                if (!ListPath.Contains(ActivePlace.ModelPath))
                {
                    ListPath.Add(ActivePlace.ModelPath);
                }
            }

            foreach (AttractActorSetup ActiveActor in Setup.ListActor)
            {
                Stage.AddActorPaths(PackPath, ActiveActor.ConfigName, ListPath);
                foreach (string MotionConfigName in ActiveActor.ArrayMotionConfigName)
                {
                    Stage.AddActorPaths(PackPath, MotionConfigName, ListPath);
                }
            }
        }

        public override void Enter(int SceneNumber)
        {
            for (int C = 0; C < ArrayCamera.Length; ++C)
            {
                ArrayCamera[C] = Stage.GetCameraPack(BrightSkyContent.GetPackedModelPath(PackPath, Setup.ArrayCameraName[C] + OpeningContent.AttractModelExtension));
            }

            foreach (AttractActorSetup ActiveActor in Setup.ListActor)
            {
                LoadActor(ActiveActor);
            }

            CreateFires();
        }

        public void Release()
        {
            foreach (OpeningTextureAnimation ActiveTextures in ArrayTextures)
            {
                if (ActiveTextures != null)
                {
                    ActiveTextures.Release();
                }
            }
        }

        /// <summary>
        /// The frame an actor's motion is at, whole, or -1 without the actor.
        /// </summary>
        public int GetActorFrame(int ActorIndex)
        {
            if (ArrayActor[ActorIndex] == null)
            {
                return -1;
            }

            return ArrayActor[ActorIndex].WholeFrame;
        }

        public override void StepMotion()
        {
            StepCamera();
            StepActorMotions(true);
            Stage.Camera.Step(false);
            for (int A = 0; A < ActorCount; ++A)
            {
                if (IsActorShown(A))
                {
                    PlaceActor(A);
                }
            }

            if (Setup.WeaponBearer != AttractSetup.NoActor)
            {
                HoldActor(AttractScenery.WeaponActor, Setup.WeaponBearer, WeaponFrame);
            }
        }

        protected override bool IsActorInWind(int ActorIndex)
        {
            switch (Setup.SceneNumber)
            {
                case AttractScenery.DranScene:
                    return ActorIndex == 1;

                case AttractScenery.GoroScene:
                    return ActorIndex <= LastGoroWindActor;
            }

            return ActorIndex == 0;
        }

        public override void StepPicture()
        {
            for (int A = 0; A < ActorCount; ++A)
            {
                if (IsActorShown(A) && ArrayTextures[A] != null)
                {
                    ArrayTextures[A].Step();
                }
            }

            StepActors();
            if (ListFire.Count > 0)
            {
                Stage.FireEffect.Animation.Step();
            }
        }

        /// <summary>
        /// The attract movie's sounds are all in its SoundProcess (AttractSounds).
        /// </summary>
        public override void StepSounds()
        {
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            Stage.Lighting = Config.Lighting;
            Stage.ApplyFog(Config, Config.FogFar);
            DrawPlaces();
            Stage.ApplyFog(null, 0f);
            DrawGround();
            DrawShadows(Config.Lighting.ArrayLightDirection[0]);
            for (int A = 0; A < ActorCount; ++A)
            {
                if (A != Setup.GroundActor && IsActorShown(A))
                {
                    DrawLitActor(A);
                }
            }

            DrawEffects();
            DrawFires();
            DrawBlur();
        }

        /// <summary>
        /// The frame of the camera's pack an actor stands on.
        /// </summary>
        protected virtual string GetFrameName(int ActorIndex)
        {
            return ActorFramePrefix + (char)('a' + ActorIndex);
        }

        /// <summary>
        /// Whether an actor hangs from its frame (SetReference) instead of standing on it, turned about Y alone.
        /// </summary>
        protected virtual bool IsActorHung(int ActorIndex)
        {
            return Stage.Script.CameraNumber == HungCamera || (Stage.Script.CameraNumber == DranCamera && ActorIndex == 0);
        }

        protected virtual void DrawPlaces()
        {
            foreach (OpeningModelPlace ActivePlace in Setup.ListPlace)
            {
                Stage.DrawPlace(ActivePlace, Config.Lighting.Ambient, FullAlpha);
            }
        }

        /// <summary>
        /// What is drawn between the maps and the shadows.
        /// </summary>
        protected virtual void DrawGround()
        {
            if (Setup.GroundActor != AttractSetup.NoActor && IsActorShown(Setup.GroundActor))
            {
                Stage.DrawActor(ArrayActor[Setup.GroundActor]);
            }
        }

        protected virtual bool IsActorShadowed(int ActorIndex)
        {
            return ActorIndex != Setup.GroundActor || Setup.IsGroundActorShadowed;
        }

        protected virtual void DrawLitActor(int ActorIndex)
        {
            Stage.DrawActor(ArrayActor[ActorIndex]);
        }

        /// <summary>
        /// What is drawn over the characters, before the fires.
        /// </summary>
        protected virtual void DrawEffects()
        {
        }

        protected void DrawShadows(Vector3 LightDirection)
        {
            Vector3 Direction = GetShadowDirection(LightDirection);
            if (Direction == Vector3.Zero)
            {
                return;
            }

            Stage.Shadows.Begin();
            for (int A = 0; A < ActorCount; ++A)
            {
                if (IsActorShown(A) && IsActorShadowed(A))
                {
                    AddActorShadow(A, Direction);
                }
            }

            Stage.Shadows.Draw(Stage.View, Stage.Projection);
            Stage.PrepareDevice();
        }

        protected void DrawFires()
        {
            if (ListFire.Count > 0)
            {
                Stage.FireEffect.Draw(Stage.Device, Stage.Billboard, Stage.View, Stage.Projection, ListFire, true, Vector3.Zero, false);
                Stage.PrepareDevice();
            }
        }

        protected void DrawBlur()
        {
            if (Setup.NearFocus > 0f)
            {
                Stage.Frame.DrawDepthOfField(Stage.Device, Stage.Projection, Setup.NearFocus, Setup.FarFocus, BlurLevel, BlurAlpha);
            }
        }

        /// <summary>
        /// An actor hangs from a frame of another's model, that frame's size left out (SetTransMatrix with its axes normalized). The frame is where
        /// the last tick's pose put it.
        /// </summary>
        protected void HoldActor(int HeldIndex, int BearerIndex, string FrameName)
        {
            OpeningActor Held = ArrayActor[HeldIndex];
            OpeningActor Bearer = ArrayActor[BearerIndex];
            if (Held == null || Bearer == null || Bearer.Character.ActiveModel == null)
            {
                return;
            }

            string NodeName = Bearer.Character.ActiveModel.FindNodeName(FrameName);
            if (NodeName.Length == 0)
            {
                return;
            }

            Bearer.Character.Pose();
            Matrix FrameWorld = Bearer.Character.GetNodeWorld(NodeName);
            FrameWorld.Right = Vector3.Normalize(FrameWorld.Right);
            FrameWorld.Up = Vector3.Normalize(FrameWorld.Up);
            FrameWorld.Backward = Vector3.Normalize(FrameWorld.Backward);
            Held.Hang(FrameWorld);
        }

        protected void EnableTextureAnimation(int ActorIndex, int Animation)
        {
            if (ArrayTextures[ActorIndex] != null)
            {
                ArrayTextures[ActorIndex].Enable(Animation);
            }
        }

        private void LoadActor(AttractActorSetup ActorSetup)
        {
            LoadActor(ActorSetup.ObjectIndex, PackPath, ActorSetup.ConfigName, ActorSetup.StartFrame);
            OpeningActor NewActor = ArrayActor[ActorSetup.ObjectIndex];
            if (NewActor == null)
            {
                return;
            }

            NewActor.Character.Scale = new Vector3(ActorSetup.Scale);
            List<string> ListConfigName = new List<string>();
            ListConfigName.Add(ActorSetup.ConfigName);
            foreach (string MotionConfigName in ActorSetup.ArrayMotionConfigName)
            {
                Stage.AddMotionSet(NewActor, PackPath, MotionConfigName);
                ListConfigName.Add(MotionConfigName);
            }

            if (ActorSetup.TextureAnimation == AttractActorSetup.NoTextureAnimation)
            {
                return;
            }

            ArrayTextures[ActorSetup.ObjectIndex] = Stage.CreateTextureAnimation(PackPath, ListConfigName);
            EnableTextureAnimation(ActorSetup.ObjectIndex, ActorSetup.TextureAnimation);
        }

        private void CreateFires()
        {
            ListFire.Clear();
            if (Setup.FireLayers == AttractSetup.NoFire)
            {
                return;
            }

            foreach (DungeonFirePoint ActiveFire in Config.ListFire)
            {
                Vector3 FirePosition = ActiveFire.Position;
                if (!Setup.AreFiresInTenths)
                {
                    FirePosition /= FirePlaceScale;
                }

                ListFire.Add(new DungeonFirePoint(FirePosition, FirePosition, Setup.FireLayers, ActiveFire.Scale));
            }
        }

        /// <summary>
        /// A CAMERA command: its frames play on the camera of the last one while the number stays, else on the scene's next.
        /// </summary>
        private void StepCamera()
        {
            OpeningScript Script = Stage.Script;
            if (!Script.IsCameraRequested)
            {
                return;
            }

            Script.IsCameraRequested = false;
            if (Script.CameraNumber != LastCameraNumber && CameraIndex < ArrayCamera.Length - 1)
            {
                ++CameraIndex;
            }

            LastCameraNumber = Script.CameraNumber;
            Stage.Camera.Play(CameraIndex, ArrayCamera[CameraIndex], Script.CameraNumber, Script.CameraStart, Script.CameraEnd, Script.CameraStep);
        }

        private void PlaceActor(int ActorIndex)
        {
            Matrix FrameWorld;
            if (!Stage.Camera.GetFrame(GetFrameName(ActorIndex), out FrameWorld))
            {
                return;
            }

            if (IsActorHung(ActorIndex))
            {
                ArrayActor[ActorIndex].Hang(FrameWorld);
            }
            else
            {
                ArrayActor[ActorIndex].Character.BaseWorld = Matrix.Identity;
                ArrayActor[ActorIndex].Follow(FrameWorld, 0f);
            }
        }
    }
}
