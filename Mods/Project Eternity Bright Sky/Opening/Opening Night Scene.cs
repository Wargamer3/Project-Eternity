using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opening's third setting (game/title/op_c.cpp): Norune's festival at night, the dance around the bonfire, the Dark Genie in the sky, and
    /// the village under its beams then burning.
    /// </summary>
    public class OpeningNightScene : OpeningActorScene
    {
        private const string ConfigPath = "opdat/norn2.cfg";
        private const string FestivalPack = "opdat/norn2/norn2b.pak";
        private const string DancePack = "opdat/norn2/ndance.pak";
        private const string GeniePack = "opdat/norn2/majin.pak";
        private const string FlyingGeniePack = "opdat/norn2/majinb.pak";
        private const string RuinPack = "opdat/norn3/norn3.pak";
        private const string FootShadowModelName = "ashikage.mds";

        private const int FestivalScene = 3;
        private const int DanceScene = 4;
        private const int GenieScene = 5;
        private const int AttackScene = 6;
        private const int BurningScene = 7;

        private const int GenieActor = 1;
        private const int GeneralActor = 3;
        private const int FlyingGenieActor = 4;
        private const int VisitorActor = 9;
        private const int HeroActor = 11;
        private const int ElderActor = 12;
        private const int GuestActor = 13;
        private const int FirstDancer = 14;
        private const int SecondDancer = 15;
        private const int ThirdDancer = 16;
        private const int MusicianActor = 17;
        private const int WatcherActor = 18;
        private const int CrowdDancer = 19;
        private const int LastDancer = 20;
        private const string GeneralSeatFrame = "f0";

        private const float FullAlpha = 128f;
        private const float WindmillStep = -0.5f;
        private const int FirstWindmill = 4;
        private const int SecondWindmill = 5;
        private const int BrokenWindmill = 74;
        private const int FallenWindmill = 75;
        private const float BrokenWindmillStep = -0.048f;
        private const float BrokenWindmillAngle = -90f;
        private const float FallenWindmillFrame = 262f;
        private const string TorchFrame = "effect";
        private const string BonfireFrame = "hikari";
        private const int TorchPlace = 67;
        private const int BonfirePlace = 41;
        private const int RuinedBonfirePlace = 26;
        private const int TorchLowColor = 80;
        private const int TorchColorRange = 49;
        private const string SunFrame = "sun3";

        private const int FestivalFireCount = 22;
        private const int DanceMusicCamera = 58;
        private const int DanceMusicTicks = 63;
        private const int GenieCamera = 70;
        private const int LastRiverCamera = 68;
        private const int FirstWaterCamera = 67;
        private const int LastWaterCamera = 68;
        private const int LastSceneryShadowCamera = 59;
        private const int LastMoonShadowCamera = 71;
        private const int GenieMusicCamera = 77;
        private const float GenieMusicFrame = 37.5f;
        private const int FirstTrailCamera = 77;
        private const int LastTrailCamera = 85;
        private const float GenieTrailAlpha = 105f;
        private const int CollapseCamera = 100;
        private const float CollapseFrame = 258f;
        private const float CollapseEndFrame = 270f;
        private const int CollapseMotion = 5;
        private const float SlowSpeed = 0.025f;
        private const float WholeSpeed = 0.5f;

        private const float FootShade = 54f;
        private const float FireZ = 300f;
        private const int FlashSprite = 1;
        private const float FlashLight = 255f;
        private const float FlashStep = 4f;
        private const int SlotCount = 3;
        private const float GenieBeamSpeed = 4.5f;
        private const float BeamSpeed = 8f;
        private const float BeamHeadSize = 32f;
        private const float WideBeamHeadSize = 48f;
        private const int SmokePeriod = 8;
        private const int WaterSize = 32;
        private const float WaterReach = 160f;
        private const float WaterHeight = -13f;
        private const int WaterfallSize = 128;
        private const float WaterfallEnd = 126f;
        private const int RiverPictureSize = 64;
        private const float RiverLastPicture = 7f;

        /// <summary>
        /// The frame of the camera's pack each object's character stands on, empty for those that stay where they are.
        /// </summary>
        private static readonly string[] ArrayActorFrame = { "", "c08a", "", "", "c08a", "point", "", "", "", "p09a", "", "c01d", "p03a", "p08a", "p05b", "p01a",
            "p12a", "p07a", "p02a", "p15a", "p16a", "", "" };

        /// <summary>
        /// The parts of the genie its beams leave from, in their order.
        /// </summary>
        private static readonly string[] ArrayBeamFrame = { "yubi", "heso", "l_asi", "r_asi", "kuti", "toutyou", "yubi", "yubi", "yubi", "heso" };
        private static readonly string[] ArrayHiddenFrame = { "win1", "light1" };
        private static readonly Vector3 SunPlace = new Vector3(420f, 400f, -30f);
        private static readonly Vector3 RiverPlace = new Vector3(50f, 100f, -100f);
        private static readonly Vector3 BonfireSoundPlace = new Vector3(0f, 0f, 300f);
        private static readonly Vector3 MoonPlace = new Vector3(-1147.01f, 2524.122f, 1603.736f);
        private static readonly Vector3 MoonTurn = new Vector3(0.49406955f, 2.3992832f, -0.07209257f);
        private static readonly Vector3 FirstSmokePlace = new Vector3(400f, 10f, -450f);
        private static readonly Vector3 SecondSmokePlace = new Vector3(-550f, 0f, 300f);

        private readonly OpeningConfig Config;
        private readonly OpeningNightLight Light;
        private readonly List<OpeningModelPlace> ListFestivalBuilding;
        private readonly List<OpeningModelPlace> ListFestivalGround;
        private readonly List<OpeningModelPlace> ListRuinedBuilding;
        private readonly List<OpeningModelPlace> ListRuinedGround;
        private readonly List<OpeningModelPlace> ListGenieSky;
        private readonly List<DungeonFirePoint> ListFestivalFire;
        private readonly List<DungeonFirePoint> ListRuinFire;
        private readonly OpeningNodeTurn FirstSails;
        private readonly OpeningNodeTurn SecondSails;
        private readonly OpeningNodeTurn RuinedSails;
        private readonly OpeningNodeTurn BrokenSails;
        private readonly OpeningBeam[] ArrayBeam;
        private readonly OpeningExplosion[] ArrayExplosion;
        private readonly DungeonWaterSurface Water;
        private readonly DungeonLighting FlashLighting;
        private CharacterModel FootShadowModel;
        private OpeningPlate WaterfallPlate;
        private OpeningPlate RiverPlate;
        private OpeningSmoke Smoke;
        private Texture2D BeamSheet;
        private Texture2D FireSheet;
        private Texture2D DustSheet;
        private int ActiveScene;
        private int LastCamera;
        private float CollapseShake;
        private float FireClock;
        private float HeroFallSpeed;
        private bool IsFlashing;
        private float Flash;
        private int GenieBeamCount;
        private int SmokeTicks;
        private float WaterfallScroll;
        private float RiverPicture;
        private int DanceTicks;
        private int GenieTicks;
        private bool IsGenieAmbienceStarted;
        private bool IsGenieMusicStarted;
        private int HeroWalkWait;
        private int HeroRunWait;
        private int GuestStepWait;
        private int ElderStepWait;

        /// <summary>
        /// The cameras Toan's poncho starts from rest under, and the wind on it.
        /// </summary>
        private const int FirstClothCamera = 59;
        private const int SecondClothCamera = 95;
        private const float WindVelocity = 0.2f;
        private static readonly Vector3 WindDirection = new Vector3(-0.1f, 0f, 0.1f);

        public OpeningNightScene(OpeningStage Stage)
            : base(Stage)
        {
            Wind.Set(WindDirection, WindVelocity);
            Config = new OpeningConfig(File.ReadAllBytes(BrightSkyContent.DataPath + ConfigPath));
            Light = new OpeningNightLight(Config.Lighting, Stage.Randomizer);
            ListFestivalBuilding = OpeningNightScenery.GetBuildings();
            ListFestivalGround = OpeningNightScenery.GetGround();
            ListRuinedBuilding = OpeningNightScenery.GetRuins();
            ListRuinedGround = OpeningNightScenery.GetRuinedGround();
            ListGenieSky = new List<OpeningModelPlace>();
            ListGenieSky.Add(CreateSkyPlace("b0203.mds", Vector3.Zero, Vector3.Zero));
            ListGenieSky.Add(CreateSkyPlace("b0204.mds", Vector3.Zero, Vector3.Zero));
            ListGenieSky.Add(CreateSkyPlace("b0302.mds", MoonPlace, MoonTurn));
            ListGenieSky.Add(CreateSkyPlace("tukikage.mds", Vector3.Zero, Vector3.Zero));
            ListFestivalFire = GetFires(Config, 0, FestivalFireCount);
            ListRuinFire = GetFires(Config, FestivalFireCount, Config.ListFire.Count);
            FirstSails = new OpeningNodeTurn("hane", Vector3.Zero, new Vector3(0f, 0f, WindmillStep));
            SecondSails = new OpeningNodeTurn("hane", Vector3.Zero, new Vector3(0f, 0f, WindmillStep));
            RuinedSails = new OpeningNodeTurn("hane", Vector3.Zero, new Vector3(0f, 0f, WindmillStep));
            BrokenSails = new OpeningNodeTurn("obj1", Vector3.Zero, new Vector3(0f, 0f, BrokenWindmillStep));
            ListFestivalBuilding[FirstWindmill].ListTurn.Add(FirstSails);
            ListFestivalBuilding[SecondWindmill].ListTurn.Add(SecondSails);
            ListRuinedBuilding[FirstWindmill].ListTurn.Add(RuinedSails);
            ListRuinedBuilding[BrokenWindmill].ListTurn.Add(BrokenSails);
            ArrayBeam = new OpeningBeam[SlotCount];
            ArrayExplosion = new OpeningExplosion[SlotCount];
            for (int S = 0; S < SlotCount; ++S)
            {
                ArrayBeam[S] = new OpeningBeam();
                ArrayExplosion[S] = new OpeningExplosion();
            }

            Water = new DungeonWaterSurface(Stage.Device, new DungeonWaterSurfaceInfo("opening", WaterSize, WaterSize, new Vector3(-WaterReach, 0f, -WaterReach),
                new Vector3(WaterReach, 0f, WaterReach), Vector3.Zero, new Vector4(0.1f, 0.015f, 0f, 2f), new Vector3(FullAlpha, FullAlpha, FullAlpha),
                new bool[] { false, false, false }, DungeonWaterSurfaceInfo.NoPart));
            Water.IsDrawn = true;
            Water.HasOwner = true;
            Water.IsOwnerShown = true;
            FlashLighting = new DungeonLighting();
            FootShadowModel = null;
            WaterfallPlate = null;
            RiverPlate = null;
            Smoke = null;
            BeamSheet = null;
            FireSheet = null;
            DustSheet = null;
            ActiveScene = FestivalScene;
            LastCamera = OpeningScript.NoCamera;
            CollapseShake = 2f;
            FireClock = 1f;
            HeroFallSpeed = DungeonEventCharacter.NoMotionSpeed;
            IsFlashing = false;
            Flash = FlashLight;
            GenieBeamCount = 0;
            SmokeTicks = 0;
            WaterfallScroll = 0f;
            RiverPicture = 0f;
            DanceTicks = 0;
            GenieTicks = 0;
            IsGenieAmbienceStarted = false;
            IsGenieMusicStarted = false;
            HeroWalkWait = 0;
            HeroRunWait = 0;
            GuestStepWait = 0;
            ElderStepWait = 0;
        }

        public override Color BackgroundColor
        {
            get
            {
                return Config.BackgroundColor;
            }
        }

        private bool IsBurning
        {
            get
            {
                return ActiveScene == BurningScene;
            }
        }

        private List<OpeningModelPlace> ListBuilding
        {
            get
            {
                if (IsBurning)
                {
                    return ListRuinedBuilding;
                }

                return ListFestivalBuilding;
            }
        }

        private List<OpeningModelPlace> ListGround
        {
            get
            {
                if (IsBurning)
                {
                    return ListRuinedGround;
                }

                return ListFestivalGround;
            }
        }

        public override void AddModelPaths(int SceneNumber, List<string> ListPath)
        {
            if (SceneNumber == BurningScene)
            {
                AddPlacePaths(ListRuinedGround, ListPath);
                AddPlacePaths(ListRuinedBuilding, ListPath);
                Stage.AddActorPaths(RuinPack, "04c01d.cfg", ListPath);
                Stage.AddActorPaths(RuinPack, "04p09a.cfg", ListPath);
                Stage.AddActorPaths(RuinPack, "04p08a.cfg", ListPath);
                Stage.AddActorPaths(RuinPack, "04p02a.cfg", ListPath);
                Stage.AddActorPaths(RuinPack, "04c08a.cfg", ListPath);
                Stage.AddActorPaths(RuinPack, "04c09a.cfg", ListPath);
                return;
            }

            AddPlacePaths(ListFestivalGround, ListPath);
            AddPlacePaths(ListFestivalBuilding, ListPath);
            Stage.AddActorPaths(FestivalPack, "04c01d.cfg", ListPath);
            Stage.AddActorPaths(FestivalPack, "04p07a.cfg", ListPath);
            Stage.AddActorPaths(FestivalPack, "04p02a.cfg", ListPath);
            Stage.AddActorPaths(FestivalPack, "04p03a.cfg", ListPath);
            Stage.AddActorPaths(FestivalPack, "04p08a.cfg", ListPath);
            if (SceneNumber == DanceScene)
            {
                Stage.AddActorPaths(DancePack, "04p05b.cfg", ListPath);
                Stage.AddActorPaths(DancePack, "04p15a.cfg", ListPath);
                Stage.AddActorPaths(DancePack, "04p16a.cfg", ListPath);
                Stage.AddActorPaths(DancePack, "04p01a.cfg", ListPath);
                Stage.AddActorPaths(DancePack, "04p12a.cfg", ListPath);
                ListPath.Add(BrightSkyContent.GetPackedModelPath(DancePack, FootShadowModelName));
            }
            else if (SceneNumber == GenieScene)
            {
                AddPlacePaths(ListGenieSky, ListPath);
                Stage.AddActorPaths(GeniePack, "04c08a.cfg", ListPath);
                Stage.AddActorPaths(GeniePack, "04c09a.cfg", ListPath);
                Stage.AddActorPaths(FlyingGeniePack, "04c08b.cfg", ListPath);
            }
        }

        public override void Enter(int SceneNumber)
        {
            ActiveScene = SceneNumber;
            Stage.Lighting = Config.Lighting;
            Stage.Camera.ProjectionScale = Config.ProjectionScale;
            switch (SceneNumber)
            {
                case FestivalScene:
                    EnterFestival();
                    break;

                case DanceScene:
                    LoadActor(FirstDancer, DancePack, "04p05b.cfg", 1f);
                    LoadActor(CrowdDancer, DancePack, "04p15a.cfg", 1f);
                    LoadActor(LastDancer, DancePack, "04p16a.cfg", 1f);
                    LoadActor(SecondDancer, DancePack, "04p01a.cfg", 300f);
                    LoadActor(ThirdDancer, DancePack, "04p12a.cfg", 300f);
                    FootShadowModel = Stage.GetModel(BrightSkyContent.GetPackedModelPath(DancePack, FootShadowModelName));
                    break;

                case GenieScene:
                    RemoveDancers();
                    LoadActor(GenieActor, GeniePack, "04c08a.cfg", 10f);
                    LoadActor(GeneralActor, GeniePack, "04c09a.cfg", 10f);
                    SetGeneralFace();
                    Stage.Sounds.UseList(OpeningContent.DemonSoundList);
                    GenieTicks = 0;
                    IsGenieMusicStarted = false;
                    break;

                case AttackScene:
                    ArrayActor[GenieActor] = null;
                    ArrayActor[GeneralActor] = null;
                    ArrayActor[FlyingGenieActor] = null;
                    break;

                case BurningScene:
                    EnterRuins();
                    break;
            }
        }

        public override void StepMotion()
        {
            int CameraNumber = Stage.Script.CameraNumber;
            Stage.Camera.NearPlane = GetNearPlane(CameraNumber);
            StepActorMotions(false);
            for (int A = 0; A < ArrayActorFrame.Length; ++A)
            {
                if (IsActorShown(A) && ArrayActorFrame[A].Length > 0)
                {
                    PlaceActor(A, ArrayActorFrame[A]);
                }
            }

            SeatGeneral();
            if (CameraNumber != LastCamera)
            {
                LastCamera = CameraNumber;
                if (CameraNumber == 75 || CameraNumber == 76)
                {
                    SetActorFrame(FlyingGenieActor, 5f);
                }

                if (CameraNumber == 76 || CameraNumber == 77)
                {
                    SetActorFrame(GenieActor, 35f);
                }
            }

            StepWindmills();
            StepCollapse(CameraNumber);
            OpeningObject FlyingGenie = Stage.Script.ArrayObject[FlyingGenieActor];
            if (FlyingGenie.LoadNumber != OpeningObject.NoLoad)
            {
                FlyingGenie.LoadNumber = OpeningObject.NoLoad;
                LoadActor(FlyingGenieActor, FlyingGeniePack, "04c08b.cfg", 5f);
            }
        }

        protected override bool IsActorInWind(int ActorIndex)
        {
            return ActorIndex == HeroActor;
        }

        protected override int GetClothSettlingSteps(int ActorIndex, int CameraNumber)
        {
            if (ActorIndex == HeroActor && (CameraNumber == FirstClothCamera || CameraNumber == SecondClothCamera))
            {
                return ClothSettlingSteps;
            }

            return 0;
        }

        public override void StepPicture()
        {
            int CameraNumber = Stage.Script.CameraNumber;
            StepFlash();
            StepActors();
            FlickerTorches();
            if (ActiveScene != GenieScene && FireClock >= 1f)
            {
                Stage.FireEffect.Animation.Step();
            }

            if (CameraNumber >= FirstWaterCamera && CameraNumber <= LastWaterCamera)
            {
                StepWater();
            }

            if (ActiveScene >= GenieScene)
            {
                StepBeams();
            }

            if (IsBurning)
            {
                StepSmoke();
            }

            if (ActiveScene >= AttackScene)
            {
                StepExplosions();
            }
        }

        public override void StepSounds()
        {
            OpeningSounds Sounds = Stage.Sounds;
            int CameraNumber = Stage.Script.CameraNumber;
            if (CameraNumber >= DanceMusicCamera && DanceTicks < DanceMusicTicks)
            {
                ++DanceTicks;
                if (DanceTicks == DanceMusicTicks)
                {
                    Sounds.PlayMusic(OpeningContent.NightSoundList, 85f);
                }
            }

            if (CameraNumber != GenieCamera)
            {
                IsGenieAmbienceStarted = false;
            }
            else if (!IsGenieAmbienceStarted)
            {
                IsGenieAmbienceStarted = true;
                Sounds.PlayAmbience(OpeningContent.DemonSoundList, 106f);
            }

            if (CameraNumber <= LastRiverCamera)
            {
                Sounds.Place(OpeningSounds.Ports.Scene, 16, 21, RiverPlace, 50f, 500f, Stage.Camera);
                Sounds.Place(OpeningSounds.Ports.Scene, 16, 22, Vector3.Zero, 50f, 500f, Stage.Camera);
                Sounds.Place(OpeningSounds.Ports.Scene, 16, 24, BonfireSoundPlace, 100f, 300f, Stage.Camera);
            }

            if (CameraNumber >= GenieCamera)
            {
                ++GenieTicks;
                OpeningNightSounds.Play(GenieTicks, Sounds);
            }

            if (ActiveScene >= GenieScene && CameraNumber == GenieMusicCamera && Stage.Camera.Frame > GenieMusicFrame && !IsGenieMusicStarted)
            {
                IsGenieMusicStarted = true;
                Sounds.PlayMusic(OpeningContent.DemonSoundList, 79f);
                Sounds.FadeAmbience(-1f);
            }

            StepFootsteps(CameraNumber);
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            int CameraNumber = Stage.Script.CameraNumber;
            float FogFar = GetFogFar(CameraNumber);
            if (ActiveScene == GenieScene)
            {
                DrawGenieSky(CameraNumber);
            }
            else
            {
                DrawVillage(CameraNumber, FogFar);
            }

            DrawDepthOfField(CameraNumber);
            if (ActiveScene == GenieScene && CameraNumber >= FirstTrailCamera && CameraNumber <= LastTrailCamera)
            {
                Stage.Frame.DrawTrail(GenieTrailAlpha);
            }

            Stage.PrepareDevice();
            DrawActors();
            if (ActiveScene == DanceScene)
            {
                DrawDanceShadows();
                DrawCrowdDancers();
            }

            if (CameraNumber >= FirstWaterCamera && CameraNumber <= LastWaterCamera)
            {
                Vector3 WaterPlace = Stage.Camera.LookAt;
                WaterPlace.Y = WaterHeight;
                Water.OwnerWorld = Matrix.CreateTranslation(WaterPlace);
                Water.Draw(Stage.Device, Stage.View, Stage.Projection, Stage.Camera.Eye, Stage.Camera.LookAt - Stage.Camera.Eye, Stage.Frame.GetSceneCopy(Stage.Device));
                Stage.PrepareDevice();
            }

            if (ActiveScene != GenieScene)
            {
                if (CameraNumber <= LastSceneryShadowCamera)
                {
                    DrawSceneryShadows();
                }

                List<DungeonFirePoint> ListFire = ListFestivalFire;
                if (IsBurning)
                {
                    ListFire = ListRuinFire;
                }

                Stage.FireEffect.Draw(Stage.Device, Stage.Billboard, Stage.View, Stage.Projection, ListFire, true, Vector3.Zero, false);
            }

            if (ActiveScene >= GenieScene)
            {
                DrawBeams();
            }

            if (IsBurning)
            {
                Smoke.Draw(Stage.Device, Stage.Billboard, Stage.View, Stage.Projection, 1);
            }

            if (ActiveScene >= AttackScene)
            {
                foreach (OpeningExplosion ActiveExplosion in ArrayExplosion)
                {
                    ActiveExplosion.Draw(Stage, FireSheet, DustSheet, CameraNumber == CollapseCamera);
                }
            }

            Stage.PrepareDevice();
        }

        private static OpeningModelPlace CreateSkyPlace(string ModelName, Vector3 Position, Vector3 Rotation)
        {
            return new OpeningModelPlace(BrightSkyContent.GetPackedModelPath(GeniePack, ModelName), string.Empty, Position, Rotation);
        }

        private void EnterFestival()
        {
            Stage.Sounds.UseList(OpeningContent.NightSoundList);
            Stage.Sounds.PlayAmbience(OpeningContent.NightSoundList, 18f);
            Stage.Sounds.Play(OpeningSounds.Ports.Scene, 16, 21, RiverPlace, 50f, 500f, Stage.Camera);
            Stage.Sounds.Play(OpeningSounds.Ports.Scene, 16, 22, Vector3.Zero, 50f, 500f, Stage.Camera);
            Stage.Sounds.Play(OpeningSounds.Ports.Scene, 16, 24, BonfireSoundPlace, 100f, 300f, Stage.Camera);

            HidePlaceNodes(ListFestivalBuilding, ArrayHiddenFrame);
            CharacterModel SkyModel = Stage.GetModel(ListFestivalGround[0].ModelPath);
            if (SkyModel != null)
            {
                SkyModel.SetNodeTransform(SkyModel.FindNodeName(SunFrame), Matrix.CreateTranslation(SunPlace));
                SkyModel.ApplyNodeTransforms();
            }

            string Prefix = OpeningContent.NightPicturePrefix;
            WaterfallPlate = Stage.CreatePlate(Prefix, "e01b20", "e01b21");
            Stage.WearPlate(ListFestivalBuilding, WaterfallPlate);
            RiverPlate = Stage.CreatePlate(Prefix, "e01b22", "e01b23");
            Stage.WearPlate(ListFestivalBuilding, RiverPlate);
            BeamSheet = Stage.GetSheet(Prefix, "beem");
            FireSheet = Stage.GetSheet(Prefix, "bakuha1");
            DustSheet = Stage.GetSheet(Prefix, "sunakemuri");
            Smoke = new OpeningSmoke(Stage.Randomizer, Stage.GetSheet(Prefix, "gray smoke"), new Rectangle[] { new Rectangle(0, 0, 64, 64),
                new Rectangle(64, 0, 64, 64), new Rectangle(0, 64, 64, 64), new Rectangle(64, 64, 64, 64) }, true, 20f, 20f, 0.15f, 0.04f, 120);

            LoadActor(HeroActor, FestivalPack, "04c01d.cfg", 10f);
            SetHeroFace();
            LoadActor(MusicianActor, FestivalPack, "04p07a.cfg", 10f);
            LoadActor(WatcherActor, FestivalPack, "04p02a.cfg", 10f);
            LoadActor(ElderActor, FestivalPack, "04p03a.cfg", 10f);
            LoadActor(GuestActor, FestivalPack, "04p08a.cfg", 10f);
        }

        private void EnterRuins()
        {
            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                ArrayActor[A] = null;
            }

            HidePlaceNodes(ListRuinedBuilding, ArrayHiddenFrame);
            HidePlaceNodes(ListRuinedGround.GetRange(0, 1), new string[] { SunFrame });
            LoadActor(HeroActor, RuinPack, "04c01d.cfg", 10f);
            SetHeroFace();
            LoadActor(VisitorActor, RuinPack, "04p09a.cfg", 5f);
            SetFace(VisitorActor, new OpeningFace(Stage.CreatePlate(OpeningContent.NightPicturePrefix, "p09a01", "p09a01an_3"), OpeningFace.Layouts.Strip,
                OpeningFace.Habits.None, 44, 40, 92, 32, 192, 2, false));
            LoadActor(GuestActor, RuinPack, "04p08a.cfg", 5f);
            LoadActor(WatcherActor, RuinPack, "04p02a.cfg", 10f);
            LoadActor(GenieActor, RuinPack, "04c08a.cfg", 10f);
            LoadActor(GeneralActor, RuinPack, "04c09a.cfg", 10f);
            SetGeneralFace();
        }

        private void RemoveDancers()
        {
            ArrayActor[FirstDancer] = null;
            ArrayActor[SecondDancer] = null;
            ArrayActor[ThirdDancer] = null;
            ArrayActor[CrowdDancer] = null;
            ArrayActor[LastDancer] = null;
            FootShadowModel = null;
        }

        private void SetHeroFace()
        {
            SetFace(HeroActor, new OpeningFace(Stage.CreatePlate(OpeningContent.NightPicturePrefix, "c01d01", "c01d01an_3"), OpeningFace.Layouts.Strip,
                OpeningFace.Habits.None, 27, 48, 78, 44, 512, 3, false));
        }

        private void SetGeneralFace()
        {
            SetFace(GeneralActor, new OpeningFace(Stage.CreatePlate(OpeningContent.NightPicturePrefix, "c09a01", "c09a01an"), OpeningFace.Layouts.Strip,
                OpeningFace.Habits.None, 10, 40, 73, 35, 448, 2, false));
        }

        private void SetActorFrame(int ActorIndex, float NewFrame)
        {
            if (ArrayActor[ActorIndex] != null)
            {
                ArrayActor[ActorIndex].Character.SetFrame(NewFrame);
            }
        }

        /// <summary>
        /// While the genie is there the general stands on its frame f0, turned with it.
        /// </summary>
        private void SeatGeneral()
        {
            if (!IsActorShown(GenieActor) || ArrayActor[GeneralActor] == null)
            {
                return;
            }

            DungeonEventCharacter Genie = ArrayActor[GenieActor].Character;
            if (Genie.Model == null || Genie.Model.FindNodeName(GeneralSeatFrame).Length == 0)
            {
                return;
            }

            Genie.Pose();
            Matrix Seat = Genie.GetNodeWorld(Genie.Model.FindNodeName(GeneralSeatFrame));
            Vector3 Right = Vector3.Normalize(new Vector3(Seat.M11, Seat.M12, Seat.M13));
            Vector3 Up = Vector3.Normalize(new Vector3(Seat.M21, Seat.M22, Seat.M23));
            Vector3 Back = Vector3.Normalize(new Vector3(Seat.M31, Seat.M32, Seat.M33));
            DungeonEventCharacter General = ArrayActor[GeneralActor].Character;
            General.Position = Seat.Translation;
            General.Rotation = new Vector3((float)Math.Atan2(Up.Z, Back.Z), (float)Math.Asin(MathHelper.Clamp(-Right.Z, -1f, 1f)), (float)Math.Atan2(Right.Y, Right.X));
        }

        private void StepWindmills()
        {
            if (!IsBurning)
            {
                ListFestivalBuilding[FirstWindmill].StepTurns();
                ListFestivalBuilding[SecondWindmill].StepTurns();
                return;
            }

            ListRuinedBuilding[FirstWindmill].StepTurns();
            ListRuinedBuilding[BrokenWindmill].StepTurns();
            BrokenSails.Angles.Z = Math.Max(BrokenSails.Angles.Z, BrokenWindmillAngle);
        }

        /// <summary>
        /// The burning windmill comes down over the last cameras: nearly still while the hero sees it, then at once.
        /// </summary>
        private void StepCollapse(int CameraNumber)
        {
            if (CameraNumber == 96)
            {
                BrokenSails.Step.Z = -0.12f;
            }
            else if (CameraNumber == 97)
            {
                CollapseShake = 2f;
                BrokenSails.Step.Z = -0.04f;
            }
            else if (CameraNumber == CollapseCamera)
            {
                float Speed = WholeSpeed;
                if (Stage.Camera.Frame < CollapseFrame)
                {
                    Speed = SlowSpeed;
                    BrokenSails.Step.Z = -0.0048f;
                    if (FireClock >= 1f)
                    {
                        FireClock = 0f;
                    }

                    FireClock += 0.1f;
                }
                else
                {
                    if (Stage.Camera.Frame < CollapseEndFrame)
                    {
                        CollapseShake = Math.Min(CollapseShake + 0.5f, 100f);
                        Stage.Camera.LookAt.Y += Stage.Randomizer.Next(10) / CollapseShake;
                    }

                    BrokenSails.Step.Z = -10f;
                    FireClock = 1f;
                }

                Stage.Camera.Speed = Speed;
                Stage.Script.CameraStep = Speed;
                HeroFallSpeed = Speed;
            }

            if (ArrayActor[HeroActor] != null)
            {
                ArrayActor[HeroActor].Character.MotionSpeed = DungeonEventCharacter.NoMotionSpeed;
                if (ArrayActor[HeroActor].Owner.Motion == CollapseMotion)
                {
                    ArrayActor[HeroActor].Character.MotionSpeed = HeroFallSpeed;
                }
            }
        }

        /// <summary>
        /// The torches are one model, and the bonfire's light another: each tick they take a colour of their own at random.
        /// </summary>
        private void FlickerTorches()
        {
            if (ActiveScene == GenieScene)
            {
                return;
            }

            Random Randomizer = Stage.Randomizer;
            int BonfireIndex = BonfirePlace;
            if (IsBurning)
            {
                BonfireIndex = RuinedBonfirePlace;
            }
            else
            {
                CharacterModel TorchModel = Stage.GetModel(ListFestivalBuilding[TorchPlace].ModelPath);
                if (TorchModel != null)
                {
                    TorchModel.SetNodeColor(TorchModel.FindNodeName(TorchFrame), new Vector3(TorchLowColor + Randomizer.Next(TorchColorRange),
                        TorchLowColor + Randomizer.Next(TorchColorRange), TorchLowColor + Randomizer.Next(TorchColorRange)));
                }
            }

            CharacterModel BonfireModel = Stage.GetModel(ListGround[BonfireIndex].ModelPath);
            if (BonfireModel != null)
            {
                BonfireModel.SetNodeColor(BonfireModel.FindNodeName(BonfireFrame), new Vector3(110 + Randomizer.Next(19), 120 + Randomizer.Next(6),
                    120 + Randomizer.Next(6)));
            }
        }

        private void StepFlash()
        {
            if (Stage.Script.Sprite == FlashSprite)
            {
                Stage.Script.Sprite = 0;
                IsFlashing = true;
                Flash = FlashLight;
            }
            else if (IsFlashing)
            {
                Flash -= FlashStep;
                Vector3 LightColor = Config.Lighting.ArrayLightColor[0];
                IsFlashing = Flash > LightColor.X || Flash > LightColor.Y || Flash > LightColor.Z;
            }
        }

        /// <summary>
        /// WaterProcess: the river ripples where the camera looks, and its pictures run while it does.
        /// </summary>
        private void StepWater()
        {
            Water.Shake(Stage.Randomizer.Next(WaterSize), Stage.Randomizer.Next(WaterSize), -0.5f);
            Water.Hamon();
            WaterfallScroll += 0.5f;
            if (WaterfallScroll > WaterfallEnd)
            {
                WaterfallScroll = 0f;
            }

            if (WaterfallPlate != null)
            {
                int Seam = (int)WaterfallScroll;
                WaterfallPlate.Begin();
                WaterfallPlate.Paste(new Rectangle(Seam, 0, WaterfallSize - Seam, WaterfallSize), 0, 0);
                WaterfallPlate.Paste(new Rectangle(0, 0, Seam, WaterfallSize), WaterfallSize - Seam, 0);
                WaterfallPlate.End(Stage.Device);
            }

            if (RiverPicture >= RiverLastPicture)
            {
                RiverPicture = 0f;
            }
            else
            {
                RiverPicture += 0.2f;
            }

            if (RiverPlate != null)
            {
                RiverPlate.Begin();
                RiverPlate.Paste(new Rectangle(0, (int)RiverPicture * RiverPictureSize, RiverPictureSize, RiverPictureSize), 0, 0);
                RiverPlate.End(Stage.Device);
            }
        }

        private void StepBeams()
        {
            OpeningScript Script = Stage.Script;
            if (Script.IsBeamRequested)
            {
                Script.IsBeamRequested = false;
                float Speed = BeamSpeed;
                if (ActiveScene == GenieScene)
                {
                    Speed = GenieBeamSpeed;
                }

                if (Script.IsDemonBeam)
                {
                    FireGenieBeam(Speed);
                }
                else
                {
                    ArrayBeam[Script.BeamSlot].Fire(Script.ArrayBeamStart[Script.BeamSlot], Script.ArrayBeamEnd[Script.BeamSlot], Speed, 0f);
                }
            }

            foreach (OpeningBeam ActiveBeam in ArrayBeam)
            {
                ActiveBeam.Step();
            }

            if (ActiveScene == GenieScene && IsActorShown(GenieActor))
            {
                ArrayBeam[Script.BeamSlot].StepHead();
            }
        }

        private void FireGenieBeam(float Speed)
        {
            if (ArrayActor[GenieActor] == null)
            {
                return;
            }

            Vector3 Start = GetGeniePlace(GenieBeamCount);
            float HeadSize = BeamHeadSize;
            if (GenieBeamCount == 2 || GenieBeamCount == 3)
            {
                HeadSize = WideBeamHeadSize;
            }

            ++GenieBeamCount;
            Vector3 Target = Vector3.Zero;
            Matrix TargetWorld;
            if (Stage.Camera.GetFrame("end", out TargetWorld))
            {
                Target = TargetWorld.Translation;
            }

            ArrayBeam[Stage.Script.BeamSlot].Fire(Start, Target, Speed, HeadSize);
        }

        /// <summary>
        /// Where the genie's beam of that number leaves its body.
        /// </summary>
        private Vector3 GetGeniePlace(int BeamNumber)
        {
            DungeonEventCharacter Genie = ArrayActor[GenieActor].Character;
            if (Genie.Model == null)
            {
                return Genie.Position;
            }

            Genie.Pose();
            return Genie.GetNodeWorld(Genie.Model.FindNodeName(ArrayBeamFrame[MathHelper.Clamp(BeamNumber, 0, ArrayBeamFrame.Length - 1)])).Translation;
        }

        private void StepSmoke()
        {
            SmokeTicks = (SmokeTicks + 1) % SmokePeriod;
            if (SmokeTicks == 0)
            {
                Smoke.Enter(FirstSmokePlace, 1.5f, 0.2f, 0.5f);
                Smoke.Enter(SecondSmokePlace, 1.5f, 0.2f, 0.5f);
            }

            Smoke.Step();
        }

        private void StepExplosions()
        {
            OpeningScript Script = Stage.Script;
            if (Script.IsBombRequested)
            {
                Script.IsBombRequested = false;
                ArrayExplosion[Script.BombSlot].Start(Script.ArrayBombPosition[Script.BombSlot], Script.ArrayBombSize[Script.BombSlot]);
            }

            foreach (OpeningExplosion ActiveExplosion in ArrayExplosion)
            {
                ActiveExplosion.Step();
            }
        }

        private void StepFootsteps(int CameraNumber)
        {
            OpeningActor Hero = ArrayActor[HeroActor];
            if (Hero != null && (Hero.Owner.Motion == 2 || Hero.Owner.Motion == 7))
            {
                // The path's own steps at the start and by the bridge.
                int FirstKey = 20;
                if ((CameraNumber == 58 && Stage.Camera.Frame < 80f) || (CameraNumber == 67 && Stage.Camera.Frame > 45f && Stage.Camera.Frame <= 70f))
                {
                    FirstKey = 32;
                }

                HeroWalkWait = StepFeet(HeroWalkWait, 4, Hero.WholeFrame, 74, FirstKey, Hero.Character.Position, 10f, 400f);
            }

            if (Hero != null && Hero.Owner.Motion == CollapseMotion)
            {
                HeroRunWait = StepFeet(HeroRunWait, 4, Hero.WholeFrame, 259, 20, Hero.Character.Position, 10f, 400f);
            }

            if (IsActorShown(GuestActor))
            {
                GuestStepWait = StepFeet(GuestStepWait, 4, ArrayActor[GuestActor].WholeFrame, 124, 20, ArrayActor[GuestActor].Character.Position, 10f, 300f);
            }

            if (ActiveScene == AttackScene && IsActorShown(ElderActor))
            {
                ElderStepWait = StepFeet(ElderStepWait, 4, ArrayActor[ElderActor].WholeFrame, 34, 20, ArrayActor[ElderActor].Character.Position, 10f, 300f);
            }
        }

        private float GetFogFar(int CameraNumber)
        {
            switch (CameraNumber)
            {
                case 58:
                case 62:
                case 90:
                    return 10000f;

                case 59:
                case 61:
                    return 600f;
            }

            return Config.FogFar;
        }

        /// <summary>
        /// The cameras that only change the fog keep the near plane of the one before.
        /// </summary>
        private float GetNearPlane(int CameraNumber)
        {
            switch (CameraNumber)
            {
                case 58:
                case 59:
                case 61:
                case 62:
                case 90:
                    if (LastCamera == OpeningScript.NoCamera)
                    {
                        return 0.5f;
                    }

                    return Stage.Camera.NearPlane;

                case 64:
                    return 6f;

                case 74:
                case 91:
                case 92:
                case 97:
                case 99:
                    return 4f;
            }

            return 8f;
        }

        /// <summary>
        /// Neither piece of the sky writes its depth: what is drawn next covers it.
        /// </summary>
        private void DrawGenieSky(int CameraNumber)
        {
            Vector3 Ambient = Config.Lighting.Ambient;
            Stage.Lighting = Config.Lighting;
            Stage.ApplyFog(null, 0f);
            for (int S = 0; S < 2; ++S)
            {
                Stage.DrawPlace(ListGenieSky[S], Ambient, FullAlpha);
                Stage.Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            }

            Stage.DrawPlace(ListGenieSky[2], Ambient, FullAlpha);
            if (CameraNumber <= LastMoonShadowCamera)
            {
                Stage.DrawPlace(ListGenieSky[3], Ambient, FullAlpha);
            }
        }

        private void DrawVillage(int CameraNumber, float FogFar)
        {
            Stage.ApplyFog(null, 0f);
            DrawLitPlace(ListGround[0]);
            Stage.ApplyFog(Config, FogFar);
            for (int B = 0; B < ListBuilding.Count; ++B)
            {
                if (IsBurning)
                {
                    bool IsFallen = CameraNumber == CollapseCamera && Stage.Camera.Frame > FallenWindmillFrame;
                    if ((B == BrokenWindmill && IsFallen) || (B == FallenWindmill && !IsFallen))
                    {
                        continue;
                    }
                }

                DrawLitPlace(ListBuilding[B]);
            }

            for (int G = 1; G < ListGround.Count; ++G)
            {
                DrawLitPlace(ListGround[G]);
            }

            Stage.ApplyFog(null, 0f);
        }

        private void DrawLitPlace(OpeningModelPlace Place)
        {
            Light.SetPlace(Place.Position, IsBurning);
            Stage.Lighting = Light.Lighting;
            Stage.DrawPlace(Place, Light.Lighting.Ambient, FullAlpha);
        }

        private void DrawDepthOfField(int CameraNumber)
        {
            float Alpha = 48f;
            switch (CameraNumber)
            {
                case 58:
                case 60:
                case 70:
                case 71:
                    return;

                case 62:
                    Alpha = 32f;
                    break;

                case 63:
                case 64:
                case 65:
                case 66:
                    Alpha = 64f;
                    break;
            }

            Stage.Frame.DrawDepthOfField(Stage.Device, Stage.Projection, 200f, 400f, 2, Alpha);
        }

        /// <summary>
        /// KageCheck: the genie, the general and the dancers cast none.
        /// </summary>
        private bool HasShadow(int ActorIndex)
        {
            switch (ActorIndex)
            {
                case GenieActor:
                case GeneralActor:
                case FlyingGenieActor:
                case 5:
                case FirstDancer:
                case SecondDancer:
                case ThirdDancer:
                case MusicianActor:
                case CrowdDancer:
                case LastDancer:
                    return false;

                case WatcherActor:
                    return IsBurning;
            }

            return true;
        }

        private void DrawActors()
        {
            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                if (!IsActorShown(A) || !HasShadow(A))
                {
                    continue;
                }

                Vector3 ShadowLight = Config.Lighting.ArrayLightDirection[0];
                if (ActiveScene != GenieScene)
                {
                    ShadowLight = OpeningNightLight.GetActorShadowLight(ArrayActor[A].Character.Position);
                }

                Stage.Shadows.Begin();
                AddActorShadow(A, GetShadowDirection(ShadowLight));
                Stage.Shadows.Draw(Stage.View, Stage.Projection);
            }

            Stage.PrepareDevice();
            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                if (IsActorShown(A))
                {
                    SetActorLight(ArrayActor[A].Character.Position);
                    Stage.DrawActor(ArrayActor[A]);
                }
            }
        }

        /// <summary>
        /// The bonfire's light; in the genie's sky the scene's own, that a flash whitens.
        /// </summary>
        private void SetActorLight(Vector3 Position)
        {
            if (ActiveScene != GenieScene)
            {
                Light.SetPlace(Position, IsBurning);
                Stage.Lighting = Light.Lighting;
                return;
            }

            FlashLighting.CopyFrom(Config.Lighting);
            if (IsFlashing)
            {
                FlashLighting.ArrayLightColor[0] = Vector3.Max(FlashLighting.ArrayLightColor[0], new Vector3(Flash, Flash, Flash));
            }

            Stage.Lighting = FlashLighting;
        }

        /// <summary>
        /// InchikiShadow: round shadows under the feet of those who dance and play.
        /// </summary>
        private void DrawDanceShadows()
        {
            for (int A = FirstDancer; A <= LastDancer; ++A)
            {
                if (!IsActorShown(A))
                {
                    continue;
                }

                if (A == MusicianActor)
                {
                    DrawFeet(ArrayActor[A].Character, "eff19", "eff7");
                }
                else
                {
                    DrawFeet(ArrayActor[A].Character, "r_foot", "l_foot");
                }
            }
        }

        private void DrawFeet(DungeonEventCharacter Character, string FirstFoot, string SecondFoot)
        {
            if (Character.Model == null)
            {
                return;
            }

            Character.Pose();
            DrawFoot(Character, FirstFoot);
            DrawFoot(Character, SecondFoot);
        }

        private void DrawFoot(DungeonEventCharacter Character, string FootFrame)
        {
            string NodeName = Character.Model.FindNodeName(FootFrame);
            if (NodeName.Length > 0)
            {
                Vector3 Foot = Character.GetNodeWorld(NodeName).Translation;
                Stage.DrawFootShadow(FootShadowModel, Foot, (float)Math.Atan2(Foot.X, Foot.Z - FireZ), FootShade, FullAlpha);
            }
        }

        /// <summary>
        /// DrawDancer: the same dancers again at three more places of the camera's pack.
        /// </summary>
        private void DrawCrowdDancers()
        {
            DrawDancerAt(CrowdDancer, "p15a1");
            DrawDancerAt(CrowdDancer, "p15a2");
            DrawDancerAt(LastDancer, "p16a1");
        }

        private void DrawDancerAt(int ActorIndex, string FrameName)
        {
            Matrix FrameWorld;
            if (!IsActorShown(ActorIndex) || !Stage.Camera.GetFrame(FrameName, out FrameWorld))
            {
                return;
            }

            DungeonEventCharacter Dancer = ArrayActor[ActorIndex].Character;
            Vector3 OldPosition = Dancer.Position;
            Vector3 OldRotation = Dancer.Rotation;
            ArrayActor[ActorIndex].Follow(FrameWorld, 0f);
            SetActorLight(Dancer.Position);
            Stage.DrawActor(ArrayActor[ActorIndex]);
            DrawFeet(Dancer, "r_foot", "l_foot");
            Dancer.Position = OldPosition;
            Dancer.Rotation = OldRotation;
        }

        private void DrawSceneryShadows()
        {
            Stage.Shadows.Begin();
            foreach (OpeningModelPlace ActivePlace in ListBuilding)
            {
                AddPlaceShadow(ActivePlace, GetShadowDirection(OpeningNightLight.GetSceneryShadowLight(ActivePlace.Position)));
            }

            Stage.Shadows.Draw(Stage.View, Stage.Projection);
            Stage.PrepareDevice();
        }

        private void DrawBeams()
        {
            foreach (OpeningBeam ActiveBeam in ArrayBeam)
            {
                ActiveBeam.Draw(Stage, BeamSheet);
            }

            if (ActiveScene == GenieScene && IsActorShown(GenieActor))
            {
                ArrayBeam[Stage.Script.BeamSlot].DrawHead(Stage, BeamSheet, GetGeniePlace(GenieBeamCount - 1));
            }
        }
    }
}
