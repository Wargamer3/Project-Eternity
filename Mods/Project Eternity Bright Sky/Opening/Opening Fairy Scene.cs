using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opening's last setting (game/title/op_d.cpp): the water where the Fairy King wakes Toan, tells him what became of the village and gives
    /// him the Atlamillia, then the meadow above what is left of Norune.
    /// </summary>
    public class OpeningFairyScene : OpeningActorScene
    {
        private const string ConfigPath = "opdat/seirei.cfg";
        private const string FairyPack = "opdat/norn4/seirei.pak";
        private const string MeadowPack = "opdat/norn4/seirei2.pak";
        private const string WaterModelName = "b0401.mds";
        private const string RippleModelName = "b0402.mds";
        private const string AuraConfigName = "atrpeff1.cfg";

        private const int WaterScene = 8;
        private const int MeadowScene = 9;
        private const int SleeperActor = 8;
        private const int HeroActor = 11;
        private const int KingActor = 21;
        private const int FirstButterfly = 5;
        private const int SecondButterfly = 22;

        private const int FirstMeadowCamera = 115;
        private const int LastRippleCamera = 105;
        private const int LightCamera = 111;
        private const int AuraCamera = 112;
        private const int CirclingCamera = 113;
        private const int FirstFlowerCamera = 120;
        private const int FlareCamera = 124;

        private const int LitSprite = 1;
        private const int FirstStillSprite = 2;
        private const int FirstExplanationSprite = 5;
        private const int SecondExplanationSprite = 6;
        private const int StillCount = 3;

        private const float FullAlpha = 128f;
        private const float FullWaterAlpha = 127f;
        private const int FogPlaceCount = 7;
        private const int FlowerPlace = 6;
        private const int SkyPlace = 7;
        private const int SunPlace = 9;
        private const string SunFrame = "sun1";
        private const string FlowerShadeFrame = "flo_S";
        private const float FlowerShadeAlpha = 70f;
        private const float SkyBrightness = 255f;
        private const float FlareClock = 0f;

        private const int RippleCount = 5;
        private const int DrawnRippleCount = 4;
        private const float RippleDelay = 0.8f;
        private const float RippleGrowth = 0.005f;
        private const float LargestRipple = 3.2f;
        private const float RippleFade = 40f;

        private const string AtlamilliaFrame = "atrp";
        private const string LightFrame = "hikari";
        private const float AuraAlpha = 32f;
        private const float AuraTurn = 0.01f;
        private const float HalfTurn = 3.14f;
        private const float AuraSparkSize = 0.2f;
        private const int AuraSparkSpread = 1;
        private const int LightSparkSpread = 2;
        private const float CirclingRadius = 25f;
        private const float CirclingHeight = 5f;
        private const float CirclingTurn = 0.03f;

        private static readonly string[] ArrayActorFrame = { "", "", "", "", "", "tyou2", "", "", "c01d", "", "", "c01d", "", "", "", "", "", "", "", "", "",
            "c03c", "tyou" };

        private static readonly string[] ArrayStillName = { "i00002", "i00006", "i00022" };
        private static readonly int[] ArrayStillFall = { 2, 2, 1 };
        private static readonly float[] ArrayRippleVolume = { 1f, 0.85f, 0.6f, 0.45f, 0.3f };
        private static readonly int[] ArrayLightKey = { 42, 44, 49, 51, 45, 47, 48 };

        /// <summary>
        /// The flower's parts other than the shade on it, which is drawn by itself.
        /// </summary>
        private static readonly string[] ArrayFlowerFrame = { "fiower01", "obj13", "1", "2", "3", "hanabira1", "obj11", "4", "5", "6", "hanabira2" };
        private static readonly Color MeadowBackground = new Color(50, 100, 255);

        private readonly OpeningConfig Config;
        private readonly List<OpeningModelPlace> ListMeadow;
        private readonly OpeningModelPlace WaterPlace;
        private readonly OpeningModelPlace FlowerShadePlace;
        private readonly DungeonLighting ActorLighting;
        private readonly float[] ArrayRippleScale;
        private readonly bool[] ArrayRippleHeard;
        private readonly Texture2D[] ArrayStillSheet;
        private readonly int[] ArrayStillFade;
        private readonly float[] ArrayLightAngle;
        private readonly OpeningFairyLight FairyLight;
        private readonly OpeningExplanation Explanation;
        private readonly DungeonLensFlare LensFlare;
        private CharacterModel RippleModel;
        private Texture2D FlareSheet;
        private OpeningActor Aura;
        private float WaterAlpha;
        private float FirstAuraAngle;
        private float SecondAuraAngle;
        private float CirclingAngle;
        private bool IsSparkTickEven;
        private int CueCamera;
        private bool IsCueDone;
        private int KingStepWait;

        /// <summary>
        /// The cameras Toan's poncho starts from rest under, on the sleeper until the last of its cameras, then on the hero; the first ones
        /// give it twice the ticks. The meadow has a wind.
        /// </summary>
        private static readonly int[] ArrayLongClothCamera = { 101, 104, 123 };
        private static readonly int[] ArrayClothCamera = { 106, 109, 112, 115, 125 };
        private const int LastSleeperClothCamera = 111;
        private const float WindVelocity = 0.2f;
        private static readonly Vector3 WindDirection = new Vector3(-0.1f, 0f, 0.1f);

        public OpeningFairyScene(OpeningStage Stage)
            : base(Stage)
        {
            Config = new OpeningConfig(File.ReadAllBytes(BrightSkyContent.DataPath + ConfigPath));
            ListMeadow = OpeningMeadowScenery.GetPlaces();
            WaterPlace = new OpeningModelPlace(BrightSkyContent.GetPackedModelPath(FairyPack, WaterModelName), string.Empty, Vector3.Zero, Vector3.Zero);
            FlowerShadePlace = new OpeningModelPlace(ListMeadow[FlowerPlace].ModelPath, string.Empty, Vector3.Zero, Vector3.Zero);
            ActorLighting = new DungeonLighting();
            ArrayRippleScale = new float[RippleCount];
            ArrayRippleHeard = new bool[RippleCount];
            for (int R = 0; R < RippleCount; ++R)
            {
                ArrayRippleScale[R] = -RippleDelay * R;
            }

            ArrayStillSheet = new Texture2D[StillCount];
            for (int S = 0; S < StillCount; ++S)
            {
                ArrayStillSheet[S] = Stage.GetSheet(OpeningContent.FairyPicturePrefix, ArrayStillName[S]);
            }

            ArrayStillFade = new int[StillCount];
            ArrayLightAngle = new float[OpeningScript.ObjectCount];
            FairyLight = new OpeningFairyLight(Stage);
            Explanation = new OpeningExplanation(Stage);
            LensFlare = new DungeonLensFlare(Stage.Device);
            RippleModel = null;
            FlareSheet = null;
            Aura = null;
            WaterAlpha = 0f;
            FirstAuraAngle = 0f;
            SecondAuraAngle = 0f;
            CirclingAngle = 0f;
            IsSparkTickEven = false;
            CueCamera = OpeningScript.NoCamera;
            IsCueDone = false;
            KingStepWait = 0;
        }

        public override Color BackgroundColor
        {
            get
            {
                if (IsInMeadow)
                {
                    return MeadowBackground;
                }

                return Config.BackgroundColor;
            }
        }

        private bool IsInMeadow
        {
            get
            {
                return Stage.Script.CameraNumber >= FirstMeadowCamera;
            }
        }

        private bool IsLightRolling
        {
            get
            {
                return Stage.Script.CameraNumber >= LightCamera && Stage.Script.CameraNumber <= CirclingCamera;
            }
        }

        public override void AddModelPaths(int SceneNumber, List<string> ListPath)
        {
            ListPath.Add(WaterPlace.ModelPath);
            ListPath.Add(BrightSkyContent.GetPackedModelPath(FairyPack, RippleModelName));
            Stage.AddActorPaths(FairyPack, "05c01d.cfg", ListPath);
            Stage.AddActorPaths(FairyPack, "05c01e.cfg", ListPath);
            Stage.AddActorPaths(FairyPack, "05c03c.cfg", ListPath);
            Stage.AddActorPaths(FairyPack, AuraConfigName, ListPath);
            if (SceneNumber == MeadowScene)
            {
                AddPlacePaths(ListMeadow, ListPath);
                Stage.AddActorPaths(MeadowPack, "buterfly.cfg", ListPath);
            }
        }

        public override void Enter(int SceneNumber)
        {
            Stage.Lighting = Config.Lighting;
            Stage.Camera.ProjectionScale = Config.ProjectionScale;
            if (SceneNumber == WaterScene)
            {
                EnterWater();
            }
            else if (SceneNumber == MeadowScene)
            {
                EnterMeadow();
            }
        }

        public override void StepMotion()
        {
            Stage.Camera.NearPlane = GetNearPlane(Stage.Script.CameraNumber);
            StepActorMotions(true);
            for (int A = 0; A < ArrayActorFrame.Length; ++A)
            {
                if (IsActorShown(A) && ArrayActorFrame[A].Length > 0)
                {
                    PlaceActor(A, ArrayActorFrame[A]);
                }
            }
        }

        protected override bool IsActorInWind(int ActorIndex)
        {
            return ActorIndex == GetClothActor(Stage.Script.CameraNumber);
        }

        protected override int GetClothSettlingSteps(int ActorIndex, int CameraNumber)
        {
            if (ActorIndex != GetClothActor(CameraNumber))
            {
                return 0;
            }

            if (Array.IndexOf(ArrayLongClothCamera, CameraNumber) >= 0)
            {
                return ClothSettlingSteps * 2;
            }

            if (Array.IndexOf(ArrayClothCamera, CameraNumber) >= 0)
            {
                return ClothSettlingSteps;
            }

            return 0;
        }

        private static int GetClothActor(int CameraNumber)
        {
            if (CameraNumber > LastSleeperClothCamera)
            {
                return HeroActor;
            }

            return SleeperActor;
        }

        public override void StepPicture()
        {
            int CameraNumber = Stage.Script.CameraNumber;
            Wind.Set(WindDirection, 0f);
            if (IsInMeadow)
            {
                Wind.Set(WindDirection, WindVelocity);
            }

            int Sprite = Stage.Script.Sprite;
            if (!IsInMeadow && Sprite == LitSprite && WaterAlpha < FullWaterAlpha)
            {
                ++WaterAlpha;
            }

            if (CameraNumber <= LastRippleCamera)
            {
                StepRipples();
            }

            StepActors();
            if (IsLightRolling)
            {
                StepCirclingLight();
            }

            StepFairyLight(CameraNumber);
            StepStills(Sprite);
            if (Sprite == FirstExplanationSprite || Sprite == SecondExplanationSprite)
            {
                Explanation.Step(Sprite == SecondExplanationSprite);
            }
        }

        public override void StepSounds()
        {
            StepCue();
            if (IsActorShown(KingActor))
            {
                KingStepWait = StepFeet(KingStepWait, 4, ArrayActor[KingActor].WholeFrame, 44, 20, ArrayActor[KingActor].Character.Position, 50f, 300f);
            }
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            int CameraNumber = Stage.Script.CameraNumber;
            Stage.Lighting = Config.Lighting;
            Stage.ApplyFog(null, 0f);
            if (IsInMeadow)
            {
                DrawMeadow(Batch, CameraNumber);
            }
            else
            {
                Stage.DrawPlace(WaterPlace, Config.Lighting.Ambient, WaterAlpha);
            }

            if (CameraNumber <= LastRippleCamera)
            {
                DrawRipples();
            }

            Stage.Frame.DrawDepthOfField(Stage.Device, Stage.Projection, 400f, 1000f, 2, 64f);
            Stage.PrepareDevice();
            DrawActors();
            DrawFairyLight(CameraNumber);

            Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            DrawStills(Batch);
            if (Stage.Script.Sprite == FirstExplanationSprite || Stage.Script.Sprite == SecondExplanationSprite)
            {
                Explanation.Draw(Batch);
            }

            Batch.End();
            Stage.PrepareDevice();
        }

        private static float GetNearPlane(int CameraNumber)
        {
            switch (CameraNumber)
            {
                case 106:
                case 107:
                case 108:
                case 112:
                case 113:
                case 121:
                case 123:
                case 125:
                    return 1f;

                case 115:
                case 118:
                case 126:
                    return 20f;
            }

            return 8f;
        }

        private void EnterWater()
        {
            LoadActor(SleeperActor, FairyPack, "05c01d.cfg", 60f);
            LoadActor(HeroActor, FairyPack, "05c01e.cfg", 75f);
            LoadActor(KingActor, FairyPack, "05c03c.cfg", 1f);
            OpeningPlate FacePlate = Stage.CreatePlate(OpeningContent.FairyPicturePrefix, "c01d01", "c01d01an_4");
            SetFace(SleeperActor, CreateHeroFace(FacePlate));
            SetFace(HeroActor, CreateHeroFace(FacePlate));
            Aura = Stage.CreateActor(FairyPack, AuraConfigName, 0, 1f);
            RippleModel = Stage.GetModel(BrightSkyContent.GetPackedModelPath(FairyPack, RippleModelName));
            Stage.Sounds.UseList(OpeningContent.FairySoundList);
        }

        private void EnterMeadow()
        {
            CharacterModel FlowerModel = Stage.GetModel(ListMeadow[FlowerPlace].ModelPath);
            if (FlowerModel != null)
            {
                ListMeadow[FlowerPlace].ListHiddenNode.Add(FlowerModel.FindNodeName(FlowerShadeFrame));
                foreach (string FlowerFrame in ArrayFlowerFrame)
                {
                    FlowerShadePlace.ListHiddenNode.Add(FlowerModel.FindNodeName(FlowerFrame));
                }
            }

            // The import wrote the game's sky colours (SkyColor) in the dome, half as bright: a vertex has no brightness past 1.
            CharacterModel SkyModel = Stage.GetModel(ListMeadow[SkyPlace].ModelPath);
            if (SkyModel != null)
            {
                SkyModel.SetColor(new Vector3(SkyBrightness));
            }

            LoadActor(SecondButterfly, MeadowPack, "buterfly.cfg", 1f);
            LoadActor(FirstButterfly, MeadowPack, "buterfly.cfg", 1f);
            FlareSheet = Stage.GetSheet(OpeningContent.FairyPicturePrefix, DungeonLensFlare.PictureName);
            Stage.Sounds.UseList(OpeningContent.MeadowSoundList);
        }

        private OpeningFace CreateHeroFace(OpeningPlate FacePlate)
        {
            return new OpeningFace(FacePlate, OpeningFace.Layouts.Movie, OpeningFace.Habits.None, 27, 48, 78, 44, 512, 0, false);
        }

        /// <summary>
        /// Each ripple is heard as it starts, the last too, that is not seen.
        /// </summary>
        private void StepRipples()
        {
            for (int R = 0; R < RippleCount; ++R)
            {
                if (ArrayRippleScale[R] < LargestRipple)
                {
                    ArrayRippleScale[R] += RippleGrowth;
                }

                if (ArrayRippleScale[R] > 0f && !ArrayRippleHeard[R])
                {
                    ArrayRippleHeard[R] = true;
                    Stage.Sounds.Play(OpeningSounds.Ports.Effect, 40, 46, ArrayRippleVolume[R]);
                }
            }
        }

        /// <summary>
        /// RollLight: at the last of its cameras the Atlamillia's light goes around it, a step for each character lit.
        /// </summary>
        private void StepCirclingLight()
        {
            if (Stage.Script.CameraNumber != CirclingCamera)
            {
                return;
            }

            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                if (IsActorShown(A))
                {
                    CirclingAngle = MathHelper.WrapAngle(CirclingAngle + CirclingTurn);
                    ArrayLightAngle[A] = CirclingAngle;
                }
            }
        }

        private void StepFairyLight(int CameraNumber)
        {
            if (IsLightTrailShown(CameraNumber))
            {
                Matrix LightWorld;
                if (Stage.Camera.GetFrame(LightFrame, out LightWorld))
                {
                    // The trail moves every other tick.
                    IsSparkTickEven = !IsSparkTickEven;
                    if (IsSparkTickEven)
                    {
                        FairyLight.Step();
                    }

                    FairyLight.Place(LightWorld.Translation, LightSparkSpread);
                }
            }
            else if ((CameraNumber == AuraCamera || CameraNumber == CirclingCamera) && IsActorShown(HeroActor))
            {
                FirstAuraAngle += AuraTurn;
                if (FirstAuraAngle > HalfTurn)
                {
                    FirstAuraAngle -= HalfTurn * 2f;
                }

                SecondAuraAngle -= AuraTurn;
                if (SecondAuraAngle < -HalfTurn)
                {
                    SecondAuraAngle += HalfTurn * 2f;
                }

                if (Aura != null && CameraNumber == AuraCamera)
                {
                    Aura.Character.Step();
                }

                FairyLight.Step();
                FairyLight.Place(GetAtlamilliaWorld().Translation, AuraSparkSpread);
                FairyLight.StepHead();
            }
        }

        /// <summary>
        /// The light comes at the king's first words, and again in the meadow once its line is through.
        /// </summary>
        private bool IsLightTrailShown(int CameraNumber)
        {
            return CameraNumber == LightCamera || ((CameraNumber == 118 || CameraNumber == 119) && Stage.Script.MessagePageWait == 0f);
        }

        private void StepStills(int Sprite)
        {
            for (int S = 0; S < StillCount; ++S)
            {
                if (Sprite != FirstStillSprite + S)
                {
                    ArrayStillFade[S] = Math.Max(ArrayStillFade[S] - ArrayStillFall[S], 0);
                }
                else if (S == 0)
                {
                    ArrayStillFade[S] = (int)FullAlpha;
                }
                else
                {
                    ArrayStillFade[S] = Math.Min(ArrayStillFade[S] + 2, (int)FullAlpha);
                }
            }
        }

        /// <summary>
        /// What OpD_SoundProcess does once at a camera, and again if the camera comes back.
        /// </summary>
        private void StepCue()
        {
            int CameraNumber = Stage.Script.CameraNumber;
            if (CameraNumber != CueCamera)
            {
                CueCamera = CameraNumber;
                IsCueDone = false;
            }

            if (IsCueDone)
            {
                return;
            }

            OpeningSounds Sounds = Stage.Sounds;
            IsCueDone = true;
            switch (CameraNumber)
            {
                case 101:
                    if (Stage.Script.MessageNumber != 101)
                    {
                        IsCueDone = false;
                        break;
                    }

                    Sounds.PlayMusic(OpeningContent.FairySoundList, 111f);
                    Sounds.PlayAmbience(OpeningContent.FairySoundList, 130f);
                    break;

                case 110:
                case 118:
                    Sounds.FadeMusic(-1f);
                    break;

                case LightCamera:
                    foreach (int LightKey in ArrayLightKey)
                    {
                        Sounds.Play(OpeningSounds.Ports.Effect, 40, LightKey, 1f);
                    }
                    break;

                case FirstMeadowCamera:
                    Sounds.PlayMusic(OpeningContent.MeadowSoundList, 108f);
                    Sounds.PlayAmbience(OpeningContent.MeadowSoundList, 24f);
                    break;

                case 123:
                    Sounds.StopSounds();
                    Sounds.StopMusic();
                    Sounds.UseList(OpeningContent.MeadowEndSoundList);
                    Sounds.PlayMusicFile(OpeningContent.EndMusicPath, 101f);
                    Sounds.PlayAmbience(OpeningContent.MeadowEndSoundList, 20f);
                    break;
            }
        }

        private void DrawMeadow(CustomSpriteBatch Batch, int CameraNumber)
        {
            Vector3 Ambient = Config.Lighting.Ambient;
            for (int P = 0; P < ListMeadow.Count; ++P)
            {
                if (P != FlowerPlace)
                {
                    ApplyMeadowFog(P);
                    Stage.DrawPlace(ListMeadow[P], Ambient, FullAlpha);
                }
            }

            if (CameraNumber >= FirstFlowerCamera)
            {
                ApplyMeadowFog(FlowerPlace);
                Stage.DrawPlace(ListMeadow[FlowerPlace], Ambient, FullAlpha);
                Stage.DrawPlace(FlowerShadePlace, Ambient, FlowerShadeAlpha);
            }

            Stage.ApplyFog(null, 0f);
            if (CameraNumber == FlareCamera)
            {
                DrawLensFlare(Batch);
            }
        }

        private void ApplyMeadowFog(int PlaceIndex)
        {
            if (PlaceIndex < FogPlaceCount)
            {
                Stage.ApplyFog(Config, Config.FogFar);
            }
            else
            {
                Stage.ApplyFog(null, 0f);
            }
        }

        private void DrawLensFlare(CustomSpriteBatch Batch)
        {
            CharacterModel SunModel = Stage.GetModel(ListMeadow[SunPlace].ModelPath);
            if (SunModel == null)
            {
                return;
            }

            Vector3 Sun = Vector3.Transform(SunModel.GetNodeMatrix(SunModel.FindNodeName(SunFrame)).Translation, ListMeadow[SunPlace].World);
            LensFlare.Measure(Stage.Device, Stage.View, Stage.Projection, Sun);
            Vector2 Place;
            if (LensFlare.IsUnhidden && DungeonLensFlare.GetScreenPlace(Sun, Stage.View, Stage.Projection, out Place) && DungeonLensFlare.IsOnFrame(Place))
            {
                Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                LensFlare.Draw(Batch, Stage.Interface, FlareSheet, Place, FlareClock);
                Batch.End();
            }

            Stage.PrepareDevice();
        }

        private void DrawRipples()
        {
            for (int R = 0; R < DrawnRippleCount; ++R)
            {
                float Scale = ArrayRippleScale[R];
                if (Scale > 0f)
                {
                    Stage.DrawModel(RippleModel, Matrix.CreateScale(Scale) * Matrix.CreateTranslation(0f, 0.01f + R / 100f, 0f), Config.Lighting.Ambient,
                        FullAlpha - RippleFade * Scale);
                }
            }
        }

        private void DrawActors()
        {
            Vector3 ShadowDirection = GetShadowDirection(Config.Lighting.ArrayLightDirection[0]);
            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                if (IsActorShown(A) && A != FirstButterfly && A != SecondButterfly)
                {
                    Stage.Shadows.Begin();
                    AddActorShadow(A, ShadowDirection);
                    Stage.Shadows.Draw(Stage.View, Stage.Projection);
                }
            }

            Stage.PrepareDevice();
            Matrix RollingWorld = GetRollingLightWorld();
            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                if (IsActorShown(A))
                {
                    if (IsLightRolling)
                    {
                        RollLight(RollingWorld.Translation, A);
                    }

                    Stage.DrawActor(ArrayActor[A]);
                    Stage.Lighting = Config.Lighting;
                }
            }
        }

        private Matrix GetRollingLightWorld()
        {
            Matrix LightWorld = Matrix.Identity;
            if (!IsLightRolling)
            {
                return LightWorld;
            }

            if (Stage.Script.CameraNumber == LightCamera)
            {
                Stage.Camera.GetFrame(LightFrame, out LightWorld);
                return LightWorld;
            }

            return GetAtlamilliaWorld();
        }

        private void RollLight(Vector3 LightPlace, int ActorIndex)
        {
            Vector3 ActorPlace = ArrayActor[ActorIndex].Character.Position;
            Vector3 Direction = new Vector3(LightPlace.X - ActorPlace.X, LightPlace.Y, LightPlace.Z - ActorPlace.Z);
            Vector3 LightColor = new Vector3(255f, 255f, 255f);
            if (Stage.Script.CameraNumber == CirclingCamera)
            {
                Direction += new Vector3((float)Math.Sin(ArrayLightAngle[ActorIndex]) * CirclingRadius, CirclingHeight,
                    (float)Math.Cos(ArrayLightAngle[ActorIndex]) * CirclingRadius);
                LightColor = new Vector3(FullAlpha, FullAlpha, FullAlpha);
            }

            ActorLighting.CopyFrom(Config.Lighting);
            if (Direction.LengthSquared() > 0f)
            {
                ActorLighting.ArrayLightDirection[1] = Vector3.Normalize(Direction);
            }

            ActorLighting.ArrayLightColor[1] = LightColor;
            Stage.Lighting = ActorLighting;
        }

        /// <summary>
        /// Where the hero holds the Atlamillia.
        /// </summary>
        private Matrix GetAtlamilliaWorld()
        {
            if (ArrayActor[HeroActor] == null || ArrayActor[HeroActor].Character.Model == null)
            {
                return Matrix.Identity;
            }

            DungeonEventCharacter Hero = ArrayActor[HeroActor].Character;
            Hero.Pose();
            return Hero.GetNodeWorld(Hero.Model.FindNodeName(AtlamilliaFrame));
        }

        private void DrawFairyLight(int CameraNumber)
        {
            if (IsLightTrailShown(CameraNumber))
            {
                float Size = 4f;
                if (CameraNumber == LightCamera)
                {
                    Size = 2f;
                }

                FairyLight.Draw(Size, LightSparkSpread);
            }
            else if ((CameraNumber == AuraCamera || CameraNumber == CirclingCamera) && IsActorShown(HeroActor))
            {
                Matrix Atlamillia = GetAtlamilliaWorld();
                if (CameraNumber == AuraCamera && Aura != null && Aura.Character.Model != null)
                {
                    Aura.Character.Pose();
                    Stage.DrawModel(Aura.Character.Model, Matrix.CreateRotationY(FirstAuraAngle) * Atlamillia, Config.Lighting.Ambient, AuraAlpha);
                    Stage.DrawModel(Aura.Character.Model, Matrix.CreateRotationY(SecondAuraAngle) * Atlamillia, Config.Lighting.Ambient, AuraAlpha);
                }

                FairyLight.Draw(AuraSparkSize, AuraSparkSpread);
                FairyLight.DrawHead(Atlamillia.Translation);
            }
        }

        private void DrawStills(CustomSpriteBatch Batch)
        {
            for (int S = 0; S < StillCount; ++S)
            {
                if (ArrayStillFade[S] > 0 && ArrayStillSheet[S] != null)
                {
                    Stage.Interface.DrawStretchedSprite(Batch, ArrayStillSheet[S], ToScreen(0, 0, 640, 448), 0, 0, 640, 448,
                        BrightSkyInterface.GetAlpha(ArrayStillFade[S]));
                }
            }
        }
    }
}
