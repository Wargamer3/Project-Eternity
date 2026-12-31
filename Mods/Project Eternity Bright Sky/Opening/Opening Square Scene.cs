using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opening's first setting, the underground square where the Dark Genie is called back (game/title/op_a.cpp): the four who watch, the
    /// dance of the priestess and her thirty-five dancers, the smoke cloud and the torches.
    /// </summary>
    public class OpeningSquareScene : OpeningScene
    {
        private const string ConfigPath = "opdat/opinfo.cfg";
        private const string DungeonPack = "opdat/dungeon/dungeon.pak";
        private const string CharacterFolder = "opdat/chara/";
        private const string PackExtension = ".chr";
        private const string ConfigExtension = ".cfg";
        private const string CloudModelName = "01cloud.mds";
        private const string FootShadowModelName = "ashikage.mds";

        private const int ActorCount = 6;
        private const int GiantActor = 0;
        private const int LeadActor = 1;
        private const int ElderActor = 2;
        private const int GeneralActor = 3;
        private const int TiltedActor = 5;
        private const int PriestessObject = 6;
        private const int DancerObject = 7;
        private const float StartFrame = 10f;
        private const float LeadStartFrame = 115f;

        private const int CrowdCount = 35;
        private const float PriestessFirstFrame = 120f;
        private const float DanceStartFrame = 225f;
        private const float DanceSecondWait = 480f;
        private const float DanceMaximumWait = 10000f;
        private const float DanceMusicWait = 5f;

        private const int EndingCamera = 44;
        private const int DescentCamera = 36;
        private const int LeadCamera = 17;
        private const int DemonCamera = 14;
        private const int CrowdFadeFrame = 249;
        private const int FirstHiddenBuildingCamera = 15;
        private const int LastHiddenBuildingCamera = 39;
        private const int BuildingWait = 700;
        private const float FullAlpha = 128f;
        private const float CrowdAlpha = 128f;
        private const float FootShade = 64f;

        private const int FlashSprite = 1;
        private const int CloudSprite = 2;
        private const float FlashStart = 1024f;
        private const int SmokePeriod = 8;
        private const float CloudGrowth = 0.005f;
        private const float CloudFullAlpha = 80f;

        private const int NoFootWindow = -1;

        /// <summary>
        /// The characters of objects 0 to 5; LOAD_OBJ brings 4 and 5 in.
        /// </summary>
        private static readonly string[] ArrayActorName = { "01c07a", "01c08a", "01c11a", "01c09a", "01c08b", "01c08c" };

        /// <summary>
        /// The frames of the camera's packs the objects stand on.
        /// </summary>
        private static readonly string[] ArrayActorFrame = { "c07a", "c08a", "c11a", "c09a", "c08a", "c08c", "p19a" };

        private static readonly string[] ArrayDanceName = { "1a", "1b", "2a", "2a", "2b", "3", "3b", "4a", "4b", "5" };

        /// <summary>
        /// The frames played of each step, the priestess's (noroi) and the dancers' (dancer), those of the American disc.
        /// </summary>
        private static readonly Point[] ArrayPriestessRange = { new Point(100, 750), new Point(201, 533), new Point(103, 798), new Point(136, 777),
            new Point(1, 352), new Point(50, 628), new Point(195, 843), new Point(103, 675), new Point(139, 542), new Point(298, 747) };
        private static readonly Point[] ArrayDancerRange = { new Point(12, 536), new Point(209, 541), new Point(111, 806), new Point(126, 767),
            new Point(1, 352), new Point(1, 628), new Point(145, 793), new Point(92, 670), new Point(139, 542), new Point(327, 782) };

        private static readonly Vector3 PriestessPlace = new Vector3(0f, 0f, 250f);
        private static readonly Vector3 LeadAmbient = new Vector3(22f, 22f, 12f);
        private static readonly Vector3 CloudPlace = new Vector3(0f, 50f, 15f);
        private static readonly Vector3 TurnedCloudPlace = new Vector3(0f, 30f, -10f);
        private static readonly Vector3 SmokePlace = new Vector3(0f, 80f, 22f);
        private static readonly Vector3 SideSmokePlace = new Vector3(-30f, 100f, 30f);
        private static readonly Vector3 BackSmokePlace = new Vector3(0f, 50f, -17f);
        private static readonly Vector3 WindPlace = new Vector3(0f, 50f, 0f);

        private readonly OpeningConfig Config;
        private readonly OpeningActor[] ArrayActor;
        private readonly Vector3[] ArrayCrowdPosition;
        private readonly float[] ArrayCrowdHeading;
        private OpeningDancer Priestess;
        private OpeningDancer Dancer;
        private OpeningFace PriestessFace;
        private int DanceStep;
        private float DanceWait;
        private OpeningPlate WaterfallPlate;
        private OpeningPlate CloudPlate;
        private OpeningSmoke Smoke;
        private CharacterModel CloudModel;
        private CharacterModel FootShadowModel;
        private Texture2D FlashSheet;

        private float BuildingAlpha;
        private int BuildingTicks;
        private float LeadLight;
        private float LeadAlpha;
        private int LeadTicks;
        private float CrowdFade;
        private bool HasCloud;
        private float CloudScale;
        private float CloudAlpha;
        private int SmokeTicks;
        private float FlashSize;
        private bool IsFlashGrowing;
        private float DescentDrop;

        private int GeneralStepWait;
        private int ElderStepWait;
        private bool IsMusicStarted;
        private bool IsCloudHeard;
        private bool IsDemonMusicStarted;

        public OpeningSquareScene(OpeningStage Stage)
            : base(Stage)
        {
            Config = new OpeningConfig(File.ReadAllBytes(BrightSkyContent.DataPath + ConfigPath));
            ArrayActor = new OpeningActor[ActorCount];
            ArrayCrowdPosition = new Vector3[CrowdCount];
            ArrayCrowdHeading = new float[CrowdCount];
            Priestess = null;
            Dancer = null;
            PriestessFace = null;
            DanceStep = 1;
            DanceWait = 0f;
            CrowdFade = CrowdAlpha;
            FlashSize = FlashStart;
        }

        public override Color BackgroundColor
        {
            get
            {
                return Config.BackgroundColor;
            }
        }

        public override void AddModelPaths(int SceneNumber, List<string> ListPath)
        {
            AddPlacePaths(Config.ListGround, ListPath);
            AddPlacePaths(Config.ListBuilding, ListPath);
            for (int A = 0; A < ActorCount; ++A)
            {
                Stage.AddActorPaths(GetActorPack(A), ArrayActorName[A] + ConfigExtension, ListPath);
            }

            foreach (string DanceName in ArrayDanceName)
            {
                ListPath.Add(GetDancePath("01p19a" + DanceName));
                ListPath.Add(GetDancePath("01p17a" + DanceName));
            }

            ListPath.Add(BrightSkyContent.GetPackedModelPath(DungeonPack, CloudModelName));
            ListPath.Add(BrightSkyContent.GetPackedModelPath(DungeonPack, FootShadowModelName));
        }

        public override void Enter(int SceneNumber)
        {
            Stage.Lighting = Config.Lighting;
            Stage.Camera.ProjectionScale = Config.ProjectionScale;
            Stage.Sounds.UseList(OpeningContent.SquareSoundList);

            string Prefix = OpeningContent.SquarePicturePrefix;
            for (int A = 0; A <= GeneralActor; ++A)
            {
                float FirstFrame = StartFrame;
                if (A == LeadActor)
                {
                    FirstFrame = LeadStartFrame;
                }

                ArrayActor[A] = Stage.CreateActor(GetActorPack(A), ArrayActorName[A] + ConfigExtension, A, FirstFrame);
            }

            SetFace(GiantActor, new OpeningFace(Stage.CreatePlate(Prefix, "c07a01", "c07a01an"), OpeningFace.Layouts.Strip, OpeningFace.Habits.None,
                42, 40, 87, 35, 256, 2, true));
            SetFace(ElderActor, new OpeningFace(Stage.CreatePlate(Prefix, "c11a01", "c11a01an"), OpeningFace.Layouts.Strip, OpeningFace.Habits.Elder,
                32, 40, 84, 35, 448, 3, true));
            SetFace(GeneralActor, new OpeningFace(Stage.CreatePlate(Prefix, "c09a01", "c09a01an"), OpeningFace.Layouts.Strip, OpeningFace.Habits.General,
                10, 40, 73, 35, 448, 2, true));

            Priestess = CreateDancer("01p19a", ArrayPriestessRange, PriestessFirstFrame, false);
            Priestess.Position = PriestessPlace;
            Priestess.Heading = MathHelper.Pi;
            Dancer = CreateDancer("01p17a", ArrayDancerRange, 1f, true);
            PriestessFace = new OpeningFace(Stage.CreatePlate(Prefix, "p19a_03", "p19a_03an"), OpeningFace.Layouts.Strip, OpeningFace.Habits.None,
                8, 40, 76, 35, 256, 2, true);
            foreach (string DanceName in ArrayDanceName)
            {
                Stage.WearPlate(Stage.GetModel(GetDancePath("01p19a" + DanceName)), PriestessFace.Plate);
            }

            PlaceCrowd();
            CloudModel = Stage.GetModel(BrightSkyContent.GetPackedModelPath(DungeonPack, CloudModelName));
            FootShadowModel = Stage.GetModel(BrightSkyContent.GetPackedModelPath(DungeonPack, FootShadowModelName));
            WaterfallPlate = Stage.CreatePlate(Prefix, "i01t06", "i01t06a");
            Stage.WearPlate(Config.ListGround, WaterfallPlate);
            Stage.WearPlate(Config.ListBuilding, WaterfallPlate);
            CloudPlate = Stage.CreatePlate(Prefix, "cloud", "cloudan");
            Stage.WearPlate(CloudModel, CloudPlate);
            Smoke = new OpeningSmoke(Stage.Randomizer, Stage.GetSheet(Prefix, "cloud2"), new Rectangle[] { new Rectangle(0, 0, 128, 128) }, false, 30f, 13f,
                0.07f, 0.04f, 120);
            FlashSheet = Stage.GetSheet(Prefix, "ex");

            // Its own ambience, heard from the square's middle.
            Stage.Sounds.Play(OpeningSounds.Ports.Scene, 16, 20, 1f);
        }

        public override void StepMotion()
        {
            Stage.Camera.NearPlane = GetNearPlane();
            Shake();
            foreach (OpeningModelPlace ActivePlace in Config.ListGround)
            {
                ActivePlace.StepTurns();
            }

            foreach (OpeningModelPlace ActivePlace in Config.ListBuilding)
            {
                ActivePlace.StepTurns();
            }

            for (int A = 0; A < ActorCount; ++A)
            {
                if (ArrayActor[A] != null && ArrayActor[A].Owner.IsShown)
                {
                    ArrayActor[A].StepMotion(true);
                }
            }

            OpeningObject PriestessOwner = Stage.Script.ArrayObject[PriestessObject];
            if (PriestessOwner.IsShown)
            {
                StepDance();
            }

            PlaceActors();
            if (PriestessOwner.IsShown)
            {
                if (PriestessOwner.IsMoved)
                {
                    Matrix FrameWorld;
                    if (Stage.Camera.GetFrame(ArrayActorFrame[PriestessObject], out FrameWorld))
                    {
                        Priestess.Position = FrameWorld.Translation;
                        Priestess.Heading = OpeningActor.GetHeading(FrameWorld) + MathHelper.Pi;
                    }
                }

                MoveCrowd();
            }

            for (int A = 0; A < ActorCount; ++A)
            {
                OpeningObject Owner = Stage.Script.ArrayObject[A];
                if (Owner.LoadNumber != OpeningObject.NoLoad)
                {
                    Owner.LoadNumber = OpeningObject.NoLoad;
                    ArrayActor[A] = Stage.CreateActor(GetActorPack(A), ArrayActorName[A] + ConfigExtension, A, StartFrame);
                }
            }
        }

        public override void StepPicture()
        {
            int CameraNumber = Stage.Script.CameraNumber;
            if (WaterfallPlate != null)
            {
                WaterfallPlate.StepScrollDown(Stage.Device);
            }

            if (CameraNumber != EndingCamera)
            {
                BuildingAlpha = 0f;
                BuildingTicks = 0;
            }
            else if (BuildingTicks > BuildingWait)
            {
                BuildingAlpha = Math.Min(BuildingAlpha + 0.1f, FullAlpha);
            }
            else
            {
                ++BuildingTicks;
            }

            for (int A = 0; A < ActorCount; ++A)
            {
                if (ArrayActor[A] != null && ArrayActor[A].Owner.IsShown)
                {
                    ArrayActor[A].Step(Stage.Device, Stage.FrameStep, Stage.Randomizer);
                }
            }

            StepLeadLight(CameraNumber);
            if (CameraNumber != EndingCamera)
            {
                CrowdFade = CrowdAlpha;
            }
            else if (Stage.Camera.Frame > CrowdFadeFrame)
            {
                CrowdFade = Math.Max(CrowdFade - 0.2f, 0f);
            }

            if (Stage.Script.ArrayObject[PriestessObject].IsShown)
            {
                if (DanceWait < 2f || DanceWait > DanceSecondWait)
                {
                    Priestess.Step();
                    Dancer.Step();
                }

                DanceWait = Math.Min(DanceWait + 1f, DanceMaximumWait);
                PriestessFace.Step(Stage.Device, Stage.Script.ArrayObject[PriestessObject], Stage.FrameStep, Stage.Randomizer);
            }

            Stage.FireEffect.Animation.Step();
            StepCloud(CameraNumber);
            StepFlash();
        }

        public override void StepSounds()
        {
            OpeningSounds Sounds = Stage.Sounds;
            if (DanceWait <= DanceMusicWait)
            {
                IsMusicStarted = false;
            }
            else if (!IsMusicStarted)
            {
                IsMusicStarted = true;
                Sounds.PlayMusic(OpeningContent.SquareSoundList, 85f);
            }

            StepFootsteps();
            Sounds.Place(OpeningSounds.Ports.Scene, 16, 20, Vector3.Zero, 200f, 500f, Stage.Camera);
            if (!HasCloud)
            {
                IsCloudHeard = false;
            }
            else if (!IsCloudHeard)
            {
                IsCloudHeard = true;
                Sounds.Play(OpeningSounds.Ports.Scene, 16, 28, 0.8f);
            }
            else if (Stage.Script.CameraNumber != EndingCamera)
            {
                Sounds.Place(OpeningSounds.Ports.Scene, 16, 28, WindPlace, 100f, 400f, Stage.Camera);
            }

            if (Stage.Script.CameraNumber != DemonCamera)
            {
                IsDemonMusicStarted = false;
            }
            else if (!IsDemonMusicStarted)
            {
                IsDemonMusicStarted = true;
                Sounds.PlayMusic(OpeningContent.DemonAwakeSoundList, 107f);
            }
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            int CameraNumber = Stage.Script.CameraNumber;
            Vector3 Ambient = Config.Lighting.Ambient;
            Stage.Lighting = Config.Lighting;
            Stage.ApplyFog(Config, Config.FogFar);

            foreach (OpeningModelPlace ActivePlace in Config.ListGround)
            {
                Stage.DrawPlace(ActivePlace, Ambient, FullAlpha);
            }

            if (CameraNumber == EndingCamera)
            {
                DrawBuildings(Vector3.Zero, BuildingAlpha);
            }
            else if (CameraNumber < FirstHiddenBuildingCamera || CameraNumber >= LastHiddenBuildingCamera)
            {
                DrawBuildings(Ambient, FullAlpha);
            }

            for (int A = 0; A < ActorCount; ++A)
            {
                if (A != LeadActor && ArrayActor[A] != null && ArrayActor[A].Owner.IsShown)
                {
                    Stage.DrawActor(ArrayActor[A]);
                    if (A == ElderActor)
                    {
                        DrawActorFeet(ArrayActor[A], "eff93", "eff99");
                    }
                    else if (A == GeneralActor)
                    {
                        DrawActorFeet(ArrayActor[A], "eff66", "eff62");
                    }
                }
            }

            DrawLead(CameraNumber);
            DrawDance(CameraNumber, Ambient);
            Stage.ApplyFog(null, 0f);
            Stage.FireEffect.Draw(Stage.Device, Stage.Billboard, Stage.View, Stage.Projection, Config.ListFire, true, Vector3.Zero, false);
            Stage.PrepareDevice();
            Stage.ApplyFog(Config, Config.FogFar);
            DrawCloud(CameraNumber);
            Stage.ApplyFog(null, 0f);
            DrawFlash(Batch);
            DrawDepthOfField(CameraNumber);
        }

        private static string GetActorPack(int ActorIndex)
        {
            if (ActorIndex <= GeneralActor)
            {
                return DungeonPack;
            }

            return CharacterFolder + ArrayActorName[ActorIndex] + PackExtension;
        }

        private static string GetDancePath(string DanceName)
        {
            return BrightSkyContent.GetPackedModelPath(CharacterFolder + DanceName + PackExtension, DanceName + ConfigExtension);
        }

        private OpeningDancer CreateDancer(string DancerName, Point[] ArrayRange, float FirstFrame, bool IsStill)
        {
            CharacterModel[] ArrayModel = new CharacterModel[ArrayDanceName.Length];
            for (int D = 0; D < ArrayDanceName.Length; ++D)
            {
                ArrayModel[D] = Stage.GetModel(GetDancePath(DancerName + ArrayDanceName[D]));
            }

            return new OpeningDancer(ArrayModel, ArrayRange, FirstFrame, IsStill);
        }

        private void SetFace(int ActorIndex, OpeningFace NewFace)
        {
            if (ArrayActor[ActorIndex] == null || NewFace.Plate == null)
            {
                return;
            }

            ArrayActor[ActorIndex].Face = NewFace;
            Stage.WearPlate(ArrayActor[ActorIndex].Character.Model, NewFace.Plate);
        }

        /// <summary>
        /// InitDancerPos: rows of three and four behind the priestess.
        /// </summary>
        private void PlaceCrowd()
        {
            float[] ArrayOddRow = { 30f, 0f, -30f };
            float[] ArrayEvenRow = { 15f, -15f, 45f, -45f };
            float RowZ = 280f;
            bool IsOddRow = true;
            int DancerIndex = 0;
            while (DancerIndex < CrowdCount)
            {
                float[] ArrayRow = ArrayEvenRow;
                if (IsOddRow)
                {
                    ArrayRow = ArrayOddRow;
                }

                for (int X = 0; X < ArrayRow.Length && DancerIndex < CrowdCount; ++X)
                {
                    ArrayCrowdPosition[DancerIndex] = new Vector3(ArrayRow[X], 0f, RowZ);
                    ArrayCrowdHeading[DancerIndex] = MathHelper.Pi;
                    ++DancerIndex;
                }

                IsOddRow = !IsOddRow;
                RowZ += 20f;
            }
        }

        /// <summary>
        /// MoveDancers: each on the frame of its own in the camera's pack.
        /// </summary>
        private void MoveCrowd()
        {
            if (!Stage.Script.ArrayObject[DancerObject].IsMoved)
            {
                return;
            }

            for (int D = 0; D < CrowdCount; ++D)
            {
                Matrix FrameWorld;
                if (Stage.Camera.GetFrame("p17a" + (D + 1), out FrameWorld))
                {
                    ArrayCrowdPosition[D] = FrameWorld.Translation;
                    ArrayCrowdHeading[D] = OpeningActor.GetHeading(FrameWorld) + MathHelper.Pi;
                }
            }
        }

        private float GetNearPlane()
        {
            switch (Stage.Script.CameraNumber)
            {
                case 2:
                case 3:
                case 15:
                case 37:
                    return 10f;

                case 0:
                case 39:
                    return 16f;

                case 40:
                case 41:
                case 42:
                case 48:
                    return 18f;
            }

            return 6f;
        }

        private void Shake()
        {
            switch (Stage.Script.CameraNumber)
            {
                case 15:
                    ShakeCamera(3);
                    break;

                case 14:
                case 16:
                case 17:
                    ShakeCamera(10);
                    break;

                case 18:
                    if (Stage.Camera.Frame < 56f)
                    {
                        ShakeCamera(15);
                    }
                    break;

                case EndingCamera:
                    if (HasCloud)
                    {
                        ShakeCamera(5);
                    }
                    break;
            }
        }

        /// <summary>
        /// LoadMotionData: both take their next file when the priestess ends hers; the dancers wait for her frame 225 to start.
        /// </summary>
        private void StepDance()
        {
            if (DanceStep >= OpeningDancer.StepCount)
            {
                return;
            }

            if (Priestess.IsStepDone)
            {
                Priestess.StartStep(DanceStep);
                Dancer.StartStep(DanceStep);
                ++DanceStep;
            }

            if (Priestess.CurrentFrame > DanceStartFrame)
            {
                Dancer.StartDance();
            }
        }

        private void PlaceActors()
        {
            for (int A = 0; A < ActorCount; ++A)
            {
                OpeningActor ActiveActor = ArrayActor[A];
                Matrix FrameWorld;
                if (ActiveActor == null || !ActiveActor.Owner.IsShown || !ActiveActor.Owner.IsMoved
                    || !Stage.Camera.GetFrame(ArrayActorFrame[A], out FrameWorld))
                {
                    continue;
                }

                ActiveActor.Follow(FrameWorld, 0f);
                if (A == TiltedActor)
                {
                    ActiveActor.Character.Rotation.X = (float)Math.Atan2(-FrameWorld.M32, FrameWorld.M33);
                }
                else if (A == ElderActor && Stage.Script.CameraNumber == DescentCamera)
                {
                    StepDescent(ActiveActor.Frame);
                    ActiveActor.Character.Position.Y -= DescentDrop;
                }
            }
        }

        /// <summary>
        /// The elder sinks a little as they land, then comes back up.
        /// </summary>
        private void StepDescent(float ActorFrame)
        {
            if (ActorFrame > 345f && ActorFrame < 350f)
            {
                DescentDrop = 1.5f;
            }
            else if (ActorFrame >= 350f)
            {
                if (DescentDrop > 0f)
                {
                    DescentDrop -= 0.1f;
                }
            }
            else
            {
                DescentDrop = 0f;
            }
        }

        /// <summary>
        /// At camera 17 the lead character comes out of the dark: their ambient first, then the lights.
        /// </summary>
        private void StepLeadLight(int CameraNumber)
        {
            if (!Stage.Script.ArrayObject[LeadActor].IsShown)
            {
                return;
            }

            if (CameraNumber != LeadCamera)
            {
                LeadAlpha = 0f;
                LeadLight = 0f;
                LeadTicks = 0;
                return;
            }

            if (LeadTicks > 180)
            {
                LeadLight = Math.Min(LeadLight + 0.5f, FullAlpha);
            }
            else
            {
                ++LeadTicks;
            }

            LeadAlpha = Math.Min(LeadAlpha + 0.5f, FullAlpha);
        }

        /// <summary>
        /// DrawCloud and SmokeProcess: once the script asked for it, the cloud grows and darkens over the square, giving off smoke.
        /// </summary>
        private void StepCloud(int CameraNumber)
        {
            if (Stage.Script.Sprite == CloudSprite)
            {
                HasCloud = true;
            }

            if (!HasCloud)
            {
                CloudScale = 0f;
                CloudAlpha = 0f;
                return;
            }

            if (CloudPlate != null)
            {
                CloudPlate.StepScrollDown(Stage.Device);
            }

            SmokeTicks = (SmokeTicks + 1) % SmokePeriod;
            if (SmokeTicks == 0)
            {
                Vector3 FrontPlace = SmokePlace;
                if (CameraNumber == 19)
                {
                    FrontPlace = SideSmokePlace;
                }

                Smoke.Enter(FrontPlace, 1.5f, 0.2f, 0.5f);
            }

            Smoke.Step();
            if (SmokeTicks == 0)
            {
                Smoke.Enter(BackSmokePlace, 1.5f, 0.2f, 0.5f);
            }

            CloudScale = Math.Min(CloudScale + CloudGrowth, 1f);
            CloudAlpha = Math.Min(CloudAlpha + 1f, CloudFullAlpha);
        }

        private void StepFlash()
        {
            if (Stage.Script.Sprite != FlashSprite)
            {
                FlashSize = FlashStart;
                IsFlashGrowing = false;
                return;
            }

            if (IsFlashGrowing)
            {
                FlashSize += FlashSize / 2f;
                if (FlashSize > 16f)
                {
                    IsFlashGrowing = false;
                }
            }
            else
            {
                FlashSize -= FlashSize / 2f;
                if (FlashSize < 2f)
                {
                    IsFlashGrowing = true;
                }
            }
        }

        /// <summary>
        /// The general's steps in his walking motions, and the elder's landing, all heard where the general stands.
        /// </summary>
        private void StepFootsteps()
        {
            OpeningActor General = ArrayActor[GeneralActor];
            OpeningActor Elder = ArrayActor[ElderActor];
            if (General == null || Elder == null)
            {
                return;
            }

            if (GeneralStepWait > 0)
            {
                --GeneralStepWait;
            }
            else
            {
                int FirstStep = NoFootWindow;
                switch (General.Owner.Motion)
                {
                    case 1:
                        FirstStep = 39;
                        break;

                    case 4:
                        FirstStep = 99;
                        break;

                    case 10:
                        FirstStep = 229;
                        break;
                }

                if (FirstStep >= 0 && (General.WholeFrame == FirstStep || General.WholeFrame == FirstStep + 10))
                {
                    int Key = 28;
                    if (General.WholeFrame != FirstStep)
                    {
                        Key = 29;
                    }

                    PlayStep(Key, General.Character.Position);
                    GeneralStepWait = 10;
                }
            }

            if (ElderStepWait > 0)
            {
                --ElderStepWait;
            }
            else if (Elder.Owner.Motion == 14 && (Elder.WholeFrame == 296 || Elder.WholeFrame == 299 || Elder.WholeFrame == 302))
            {
                int Key = 28;
                if (Elder.WholeFrame == 299)
                {
                    Key = 29;
                }

                PlayStep(Key, General.Character.Position);
                ElderStepWait = 5;
            }
        }

        private void PlayStep(int Key, Vector3 Position)
        {
            Stage.Sounds.Play(OpeningSounds.Ports.Effect, 21, Key, Position, 100f, 500f, Stage.Camera);
        }

        private void DrawBuildings(Vector3 Ambient, float Alpha)
        {
            foreach (OpeningModelPlace ActivePlace in Config.ListBuilding)
            {
                Stage.DrawPlace(ActivePlace, Ambient, Alpha);
            }
        }

        private void DrawActorFeet(OpeningActor Actor, string FirstFoot, string SecondFoot)
        {
            CharacterModel ActorModel = Actor.Character.Model;
            if (ActorModel == null)
            {
                return;
            }

            DrawFoot(Actor.Character.GetNodeWorld(ActorModel.FindNodeName(FirstFoot)).Translation);
            DrawFoot(Actor.Character.GetNodeWorld(ActorModel.FindNodeName(SecondFoot)).Translation);
        }

        private void DrawFoot(Vector3 Foot)
        {
            Stage.DrawFootShadow(FootShadowModel, Foot, (float)Math.Atan2(Foot.X, Foot.Z), FootShade, CrowdFade);
        }

        private void DrawLead(int CameraNumber)
        {
            OpeningActor Lead = ArrayActor[LeadActor];
            if (Lead == null || !Lead.Owner.IsShown)
            {
                return;
            }

            if (CameraNumber != LeadCamera)
            {
                Lead.Character.AmbientAlpha = DungeonEventCharacter.NoAmbientAlpha;
                Stage.DrawActor(Lead);
                return;
            }

            DungeonLighting DimLighting = new DungeonLighting();
            DimLighting.CopyFrom(Config.Lighting);
            DimLighting.Ambient = LeadAmbient;
            Vector3 LightLimit = new Vector3(LeadLight, LeadLight, LeadLight);
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                DimLighting.ArrayLightColor[L] = Vector3.Min(DimLighting.ArrayLightColor[L], LightLimit);
            }

            Stage.Lighting = DimLighting;
            Lead.Character.AmbientAlpha = LeadAlpha;
            Stage.DrawActor(Lead);
            Stage.Lighting = Config.Lighting;
        }

        private void DrawDance(int CameraNumber, Vector3 Ambient)
        {
            if (Stage.Script.ArrayObject[PriestessObject].IsShown)
            {
                Matrix PriestessWorld = Priestess.World;
                Priestess.Pose();
                Stage.DrawModel(Priestess.Model, PriestessWorld, Ambient, CrowdFade);
                DrawFoot(Priestess.GetFramePosition("eff20", PriestessWorld));
                DrawFoot(Priestess.GetFramePosition("eff14", PriestessWorld));
            }

            if (!Stage.Script.ArrayObject[DancerObject].IsShown)
            {
                return;
            }

            Dancer.Pose();
            int ShownCount = GetCrowdCount(CameraNumber);
            for (int D = 0; D < ShownCount; ++D)
            {
                Dancer.Position = ArrayCrowdPosition[D];
                Dancer.Heading = ArrayCrowdHeading[D];
                Matrix DancerWorld = Dancer.World;
                Stage.DrawModel(Dancer.Model, DancerWorld, Ambient, CrowdFade);
                DrawFoot(Dancer.GetFramePosition("r_foot", DancerWorld));
                DrawFoot(Dancer.GetFramePosition("l_foot", DancerWorld));
            }
        }

        private static int GetCrowdCount(int CameraNumber)
        {
            switch (CameraNumber)
            {
                case 0:
                    return 28;

                case 3:
                case 7:
                case 8:
                case 39:
                case 43:
                    return 30;

                case 9:
                    return 25;

                case 10:
                    return 15;

                case 45:
                    return 14;
            }

            return CrowdCount;
        }

        private void DrawCloud(int CameraNumber)
        {
            if (!HasCloud || CloudModel == null)
            {
                return;
            }

            Matrix CloudWorld = Matrix.CreateScale(CloudScale) * Matrix.CreateTranslation(CloudPlace);
            if (CameraNumber == EndingCamera || CameraNumber == 16)
            {
                CloudWorld = Matrix.CreateScale(CloudScale) * Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateTranslation(TurnedCloudPlace);
            }

            if (CloudScale > 0f)
            {
                Stage.DrawModel(CloudModel, CloudWorld, Vector3.Zero, CloudAlpha);
            }

            Smoke.Draw(Stage.Device, Stage.Billboard, Stage.View, Stage.Projection, 2);
            Stage.PrepareDevice();
        }

        /// <summary>
        /// A light that bursts and goes on beating, at the top of the frame.
        /// </summary>
        private void DrawFlash(CustomSpriteBatch Batch)
        {
            if (Stage.Script.Sprite != FlashSprite || FlashSheet == null)
            {
                return;
            }

            int Alpha = Math.Max((int)(FullAlpha - FlashSize / 4f), 0);
            Rectangle Target = ToScreen((int)(272f - FlashSize / 2f), (int)(10f - FlashSize / 2f), (int)(128f + FlashSize), (int)(128f + FlashSize));
            Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            Stage.Interface.DrawStretchedSprite(Batch, FlashSheet, Target, 0, 0, 128, 128, BrightSkyInterface.GetColor(128, 128, 128, Alpha));
            Batch.End();
            Stage.PrepareDevice();
        }

        private void DrawDepthOfField(int CameraNumber)
        {
            switch (CameraNumber)
            {
                case 0:
                case 43:
                case 45:
                case 47:
                    return;

                case 3:
                case 10:
                case 24:
                case 25:
                    Stage.Frame.DrawDepthOfField(Stage.Device, Stage.Projection, 50f, 50f, 1, 56f);
                    return;
            }

            Stage.Frame.DrawDepthOfField(Stage.Device, Stage.Projection, 200f, 400f, 2, 40f);
        }
    }
}
