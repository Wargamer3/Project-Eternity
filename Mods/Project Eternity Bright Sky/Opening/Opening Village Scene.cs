using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opening's second setting, Norune on the festival's evening (game/title/op_b.cpp): Paige coming through the village, then the hero and
    /// his mother at home.
    /// </summary>
    public class OpeningVillageScene : OpeningActorScene
    {
        private const string VillageConfigPath = "opdat/norn.cfg";
        private const string HouseConfigPath = "opdat/toan.cfg";
        private const string HousePath = "opdat/toan/t0101.mds";
        private const string TablewarePack = "opdat/toan/03komono.chr";
        private const string TablewareConfig = "03komono.cfg";
        private const string CharacterFolder = "opdat/chara/";
        private const string PackExtension = ".chr";
        private const string ConfigExtension = ".cfg";

        private const int VillageScene = 1;
        private const int HeroActor = 8;
        private const int VisitorActor = 9;
        private const int MotherActor = 10;
        private const int WakingActor = 11;
        private const float StartFrame = 10f;
        private const float WakingStartFrame = 160f;

        private const int FirstWindmill = 4;
        private const int SecondWindmill = 5;
        private const float WindmillStep = -0.5f;
        private const int TorchPlace = 54;
        private const string TorchFrame = "effect";
        private const int TorchLowColor = 80;
        private const int TorchColorRange = 49;
        private const string SunFrame = "sun3";
        private const float FullAlpha = 128f;
        private const float VillageNearPlane = 0.5f;

        private const string DoorFrame = "door_1";
        private const int OpenDoorSprite = 1;
        private const int CloseDoorSprite = 2;
        private const int EmptyBowlSprite = 3;
        private const float DoorOpenAngle = -85f;
        private const float DoorOpenStep = -2.8f;
        private const float DoorCloseStep = 1.2f;
        private const int QuietCamera = 55;
        private const int MotherWalkMotion = 6;
        private const float PathFrame = 387f;

        private const int StovePictureSize = 64;
        private const float StoveLastPicture = 7f;

        /// <summary>
        /// The frame of the camera's pack each character stands on, from the hero's object on.
        /// </summary>
        private static readonly string[] ArrayActorFrame = { "c01d", "p09a", "p10a", "c01d" };
        private static readonly string[] ArrayHiddenFrame = { "win1", "light1" };
        private static readonly Vector3 SunMove = new Vector3(0f, 30f, -300f);
        private static readonly Vector3 RiverPlace = new Vector3(50f, 50f, -100f);

        private readonly OpeningConfig VillageConfig;
        private readonly OpeningConfig HouseConfig;
        private readonly List<OpeningModelPlace> ListBuilding;
        private readonly List<OpeningModelPlace> ListGround;
        private readonly OpeningModelPlace House;
        private readonly OpeningNodeTurn Door;
        private List<DungeonFirePoint> ListFire;
        private OpeningConfig Config;
        private OpeningActor Tableware;
        private OpeningPlate StovePlate;
        private float StovePicture;
        private float DoorTarget;
        private float DoorStep;
        private int VisitorStepWait;
        private int MotherStepWait;

        /// <summary>
        /// The cameras Toan's poncho starts from rest under, asleep and awake.
        /// </summary>
        private const int HeroClothCamera = 51;
        private const int WakingClothCamera = 57;

        public OpeningVillageScene(OpeningStage Stage)
            : base(Stage)
        {
            VillageConfig = new OpeningConfig(File.ReadAllBytes(BrightSkyContent.DataPath + VillageConfigPath));
            HouseConfig = new OpeningConfig(File.ReadAllBytes(BrightSkyContent.DataPath + HouseConfigPath));
            ListBuilding = OpeningVillageScenery.GetBuildings();
            ListGround = OpeningVillageScenery.GetGround();
            House = new OpeningModelPlace(OpeningConfig.GetModelPath(HousePath), string.Empty, Vector3.Zero, Vector3.Zero);
            Door = new OpeningNodeTurn(DoorFrame, Vector3.Zero, Vector3.Zero);
            House.ListTurn.Add(Door);
            ListBuilding[FirstWindmill].ListTurn.Add(new OpeningNodeTurn("hane", Vector3.Zero, new Vector3(0f, 0f, WindmillStep)));
            ListBuilding[SecondWindmill].ListTurn.Add(new OpeningNodeTurn("hane", Vector3.Zero, new Vector3(0f, 0f, WindmillStep)));
            ListFire = new List<DungeonFirePoint>();
            Config = VillageConfig;
            Tableware = null;
            StovePlate = null;
            StovePicture = 0f;
            DoorTarget = 0f;
            DoorStep = 0f;
            VisitorStepWait = 0;
            MotherStepWait = 0;
        }

        public override Color BackgroundColor
        {
            get
            {
                return Config.BackgroundColor;
            }
        }

        private bool IsOutside
        {
            get
            {
                return Config == VillageConfig;
            }
        }

        public override void AddModelPaths(int SceneNumber, List<string> ListPath)
        {
            Stage.AddActorPaths(GetPack("03p09a"), "03p09a" + ConfigExtension, ListPath);
            if (SceneNumber == VillageScene)
            {
                AddPlacePaths(ListGround, ListPath);
                AddPlacePaths(ListBuilding, ListPath);
                return;
            }

            ListPath.Add(House.ModelPath);
            Stage.AddActorPaths(TablewarePack, TablewareConfig, ListPath);
            Stage.AddActorPaths(GetPack("03p10a"), "03p10a" + ConfigExtension, ListPath);
            Stage.AddActorPaths(GetPack("03c01d"), "03c01d" + ConfigExtension, ListPath);
            Stage.AddActorPaths(GetPack("03c01d2"), "03c01d2" + ConfigExtension, ListPath);
        }

        public override void Enter(int SceneNumber)
        {
            if (SceneNumber == VillageScene)
            {
                EnterVillage();
            }
            else
            {
                EnterHouse();
            }

            Stage.Camera.ProjectionScale = Config.ProjectionScale;
            Stage.Camera.NearPlane = VillageNearPlane;
            Stage.Lighting = Config.Lighting;
            ListFire = GetFires(Config, 0, Config.ListFire.Count);
        }

        public override void StepMotion()
        {
            Stage.Camera.NearPlane = VillageNearPlane;
            StepActorMotions(false);
            for (int A = 0; A < ArrayActorFrame.Length; ++A)
            {
                PlaceActor(HeroActor + A, ArrayActorFrame[A]);
            }

            if (IsOutside)
            {
                ListBuilding[FirstWindmill].StepTurns();
                ListBuilding[SecondWindmill].StepTurns();
                return;
            }

            if (Stage.Script.Sprite == OpenDoorSprite)
            {
                DoorTarget = DoorOpenAngle;
                DoorStep = DoorOpenStep;
            }
            else if (Stage.Script.Sprite == CloseDoorSprite)
            {
                DoorTarget = 0f;
                DoorStep = DoorCloseStep;
            }

            Door.Angles.Y += DoorStep;
            if ((DoorStep < 0f && Door.Angles.Y <= DoorTarget) || (DoorStep > 0f && Door.Angles.Y >= DoorTarget))
            {
                Door.Angles.Y = DoorTarget;
                DoorStep = 0f;
            }
        }

        protected override int GetClothSettlingSteps(int ActorIndex, int CameraNumber)
        {
            if ((ActorIndex == HeroActor && CameraNumber == HeroClothCamera) || (ActorIndex == WakingActor && CameraNumber == WakingClothCamera))
            {
                return ClothSettlingSteps;
            }

            return 0;
        }

        public override void StepPicture()
        {
            Stage.FireEffect.Animation.Step();
            StepActors();
            if (IsOutside)
            {
                FlickerTorches();
                return;
            }

            if (Tableware != null)
            {
                Tableware.Character.Step();
            }

            if (Stage.Script.Sprite == EmptyBowlSprite)
            {
                HideActorNode(HeroActor, "soup_nakami");
            }

            StepStove();
        }

        public override void StepSounds()
        {
            OpeningSounds Sounds = Stage.Sounds;
            OpeningActor Visitor = ArrayActor[VisitorActor];
            if (IsOutside)
            {
                if (Visitor != null && Visitor.Owner.Motion == 0)
                {
                    int FirstKey = 20;
                    if (Stage.Camera.Frame >= PathFrame)
                    {
                        FirstKey = 32;
                    }

                    VisitorStepWait = StepFeet(VisitorStepWait, 4, Visitor.WholeFrame, 29, FirstKey, Visitor.Character.Position, 10f, 400f);
                }

                Sounds.Place(OpeningSounds.Ports.Scene, 16, 21, RiverPlace, 100f, 400f, Stage.Camera);
                return;
            }

            if (Stage.Script.Sprite == OpenDoorSprite)
            {
                Sounds.SetMusicShare(1f);
                Sounds.SetAmbienceShare(0.7f);
            }

            OpeningActor Mother = ArrayActor[MotherActor];
            if (Stage.Script.CameraNumber == QuietCamera)
            {
                Sounds.SetMusicShare(0.5f);
                Sounds.SetAmbienceShare(0.1f);
                if (Mother != null && Visitor != null && Mother.Owner.Motion == MotherWalkMotion)
                {
                    MotherStepWait = StepFeet(MotherStepWait, 5, Mother.WholeFrame, 135, 32, Visitor.Character.Position, 50f, 300f);
                }
            }

            if (Mother != null)
            {
                Sounds.Place(OpeningSounds.Ports.Effect, 40, 39, Mother.Character.Position, 100f, 200f, Stage.Camera);
            }
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            Vector3 Ambient = Config.Lighting.Ambient;
            Stage.Lighting = Config.Lighting;
            Stage.ApplyFog(null, 0f);
            if (IsOutside)
            {
                Stage.DrawPlace(ListGround[0], Ambient, FullAlpha);
                Stage.ApplyFog(Config, Config.FogFar);
                foreach (OpeningModelPlace ActivePlace in ListBuilding)
                {
                    Stage.DrawPlace(ActivePlace, Ambient, FullAlpha);
                }

                for (int G = 1; G < ListGround.Count; ++G)
                {
                    Stage.DrawPlace(ListGround[G], Ambient, FullAlpha);
                }

                Stage.ApplyFog(null, 0f);
            }
            else
            {
                Stage.DrawPlace(House, Ambient, FullAlpha);
            }

            Stage.FireEffect.Draw(Stage.Device, Stage.Billboard, Stage.View, Stage.Projection, ListFire, true, Vector3.Zero, false);
            Stage.PrepareDevice();

            Vector3 ShadowDirection = GetShadowDirection(Config.Lighting.ArrayLightDirection[0]);
            Stage.Shadows.Begin();
            for (int A = HeroActor; A <= WakingActor; ++A)
            {
                if (IsActorShown(A))
                {
                    AddActorShadow(A, ShadowDirection);
                }
            }

            Stage.Shadows.Draw(Stage.View, Stage.Projection);
            Stage.PrepareDevice();
            for (int A = HeroActor; A <= WakingActor; ++A)
            {
                if (IsActorShown(A))
                {
                    Stage.DrawActor(ArrayActor[A]);
                }
            }

            if (!IsOutside)
            {
                Stage.DrawActor(Tableware);
                return;
            }

            Stage.Shadows.Begin();
            foreach (OpeningModelPlace ActivePlace in ListBuilding)
            {
                AddPlaceShadow(ActivePlace, ShadowDirection);
            }

            Stage.Shadows.Draw(Stage.View, Stage.Projection);
            Stage.Frame.DrawDepthOfField(Stage.Device, Stage.Projection, 300f, 1000f, 2, 64f);
            Stage.PrepareDevice();
        }

        private static string GetPack(string CharacterName)
        {
            return CharacterFolder + CharacterName + PackExtension;
        }

        private void EnterVillage()
        {
            Config = VillageConfig;
            Stage.Sounds.UseList(OpeningContent.VillageSoundList);
            Stage.Sounds.PlayMusic(OpeningContent.VillageSoundList, 58f);
            Stage.Sounds.PlayAmbience(OpeningContent.VillageSoundList, 18f);
            Stage.Sounds.Play(OpeningSounds.Ports.Scene, 16, 22, 0.6f);
            Stage.Sounds.Play(OpeningSounds.Ports.Scene, 16, 21, 1f);

            HidePlaceNodes(ListBuilding, ArrayHiddenFrame);
            CharacterModel SkyModel = Stage.GetModel(ListGround[0].ModelPath);
            if (SkyModel != null)
            {
                SkyModel.SetNodeTransform(SkyModel.FindNodeName(SunFrame), Matrix.CreateTranslation(SunMove));
                SkyModel.ApplyNodeTransforms();
            }

            LoadActor(VisitorActor, GetPack("03p09a"), "03p09a" + ConfigExtension, StartFrame);
            SetFace(VisitorActor, new OpeningFace(Stage.CreatePlate(OpeningContent.VillagePicturePrefix, "p09a01", "p09a01an_2"), OpeningFace.Layouts.Strip,
                OpeningFace.Habits.None, 44, 40, 92, 32, 256, 2, false));
        }

        private void EnterHouse()
        {
            Config = HouseConfig;
            Door.Angles = Vector3.Zero;
            DoorTarget = 0f;
            DoorStep = 0f;
            StovePlate = Stage.CreatePlate(OpeningContent.VillagePicturePrefix, "i01e01", "i01e01_a");
            Stage.WearPlate(Stage.GetModel(House.ModelPath), StovePlate);
            Tableware = Stage.CreateActor(TablewarePack, TablewareConfig, 0, StartFrame);
            LoadActor(MotherActor, GetPack("03p10a"), "03p10a" + ConfigExtension, StartFrame);
            HideActorNode(MotherActor, "soup_nakami2");
            LoadActor(HeroActor, GetPack("03c01d"), "03c01d" + ConfigExtension, StartFrame);
            LoadActor(WakingActor, GetPack("03c01d2"), "03c01d2" + ConfigExtension, WakingStartFrame);

            Stage.Sounds.Stop(OpeningSounds.Ports.Scene, 16, 22);
            Stage.Sounds.Stop(OpeningSounds.Ports.Scene, 16, 21);
            Stage.Sounds.SetMusicShare(0.5f);
            Stage.Sounds.SetAmbienceShare(0.1f);
        }

        /// <summary>
        /// The torches are one model: each tick their glow takes a colour of its own at random.
        /// </summary>
        private void FlickerTorches()
        {
            CharacterModel TorchModel = Stage.GetModel(ListBuilding[TorchPlace].ModelPath);
            if (TorchModel != null)
            {
                Random Randomizer = Stage.Randomizer;
                TorchModel.SetNodeColor(TorchModel.FindNodeName(TorchFrame), new Vector3(TorchLowColor + Randomizer.Next(TorchColorRange),
                    TorchLowColor + Randomizer.Next(TorchColorRange), TorchLowColor + Randomizer.Next(TorchColorRange)));
            }
        }

        /// <summary>
        /// setTexAnime: the stove's fire, eight pictures down a strip, two ticks each.
        /// </summary>
        private void StepStove()
        {
            if (StovePlate == null)
            {
                return;
            }

            StovePlate.Begin();
            StovePlate.Paste(new Rectangle(0, (int)StovePicture * StovePictureSize, StovePictureSize, StovePictureSize), 0, 0);
            StovePlate.End(Stage.Device);
            StovePicture += 0.5f;
            if (StovePicture > StoveLastPicture)
            {
                StovePicture = 0f;
            }
        }
    }
}
