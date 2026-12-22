using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's first scene, Dark Heaven Castle in its storm (InitProcA and DrawProcA): the characters hang from the camera's frames under
    /// lights of their own, the sky turns around the camera, and the lightning raises every light, then falls back.
    /// </summary>
    public class AttractCastleScene : AttractScene
    {
        public const int FirstBat = 4;

        /// <summary>
        /// The two bats that shrink in the third shot.
        /// </summary>
        private const int DranCamera = 2;
        private const int SmallBat = 6;
        private const int LastSmallBat = 8;
        private const float SmallBatScale = 2f;

        private const int FlashOdds = 127;
        private const int FlashLevel = 254;
        private const int FlashTicks = 4;
        private const int FlashFall = 2;
        private const int FirstThunder = 67;
        private const int ThunderCount = 6;
        private const int ThunderClap = 74;
        private const float FirstFlashFrame = 20f;

        private const int LightningTurnRange = 10;
        private const float SkyTurnStep = 0.015f;
        private const float FarSkyTurnStep = 0.05f;
        private const float SkyAmbient = 90f;
        private const string LightningFrame = "inazuma";
        private static readonly string[] ArrayFrameName = { "c12a", "c12a", "c08a", "c08a", "e04a1", "e04a2", "e04a3", "e04a4", "e04a5" };

        /// <summary>
        /// The colours of the characters' first two lights.
        /// </summary>
        private static readonly Vector3 FirstCharacterColor = new Vector3(100f, 80f, 60f);
        private static readonly Vector3 SecondCharacterColor = new Vector3(90f, 90f, 50f);

        private readonly DungeonLighting CharacterLighting;
        private readonly DungeonLighting FlashedLighting;
        private readonly DungeonLighting SceneLighting;
        private readonly OpeningModelPlace Sky;
        private readonly OpeningModelPlace Castle;
        private readonly OpeningNodeTurn LightningTurn;
        private string LightningNode;
        private int Flash;
        private int LightningTicks;
        private bool IsFirstFlashDone;

        /// <summary>
        /// The thunder this tick asks for, or 0.
        /// </summary>
        public int Thunder;

        public AttractCastleScene(OpeningStage Stage, AttractSetup Setup)
            : base(Stage, Setup)
        {
            CharacterLighting = new DungeonLighting();
            CharacterLighting.CopyFrom(Config.Lighting);
            CharacterLighting.ArrayLightColor[0] = FirstCharacterColor;
            CharacterLighting.ArrayLightColor[1] = SecondCharacterColor;
            CharacterLighting.ArrayLightColor[2] = Vector3.Zero;
            CharacterLighting.ArrayLightColor[3] = Vector3.Zero;
            FlashedLighting = new DungeonLighting();
            FlashedLighting.CopyFrom(CharacterLighting);
            SceneLighting = new DungeonLighting();
            SceneLighting.CopyFrom(Config.Lighting);

            Sky = Setup.ListPlace[0];
            Castle = Setup.ListPlace[1];
            LightningTurn = new OpeningNodeTurn(LightningFrame, Vector3.Zero, new Vector3(0f, SkyTurnStep, 0f));
            Sky.ListTurn.Add(new OpeningNodeTurn("tenkyu", Vector3.Zero, new Vector3(0f, SkyTurnStep, 0f)));
            Sky.ListTurn.Add(new OpeningNodeTurn("tenkyu2", Vector3.Zero, new Vector3(SkyTurnStep, 0f, 0f)));
            Sky.ListTurn.Add(new OpeningNodeTurn("tenkyu3", Vector3.Zero, new Vector3(FarSkyTurnStep, 0f, 0f)));
            Sky.ListTurn.Add(LightningTurn);
            LightningNode = string.Empty;
            Flash = 0;
            LightningTicks = 0;
            IsFirstFlashDone = false;
            Thunder = 0;
        }

        public override void Enter(int SceneNumber)
        {
            base.Enter(SceneNumber);
            CharacterModel SkyModel = Stage.GetModel(Sky.ModelPath);
            if (SkyModel != null)
            {
                LightningNode = SkyModel.FindNodeName(LightningFrame);
            }

            HideLightning();
        }

        public override void StepMotion()
        {
            foreach (OpeningNodeTurn ActiveTurn in Sky.ListTurn)
            {
                if (ActiveTurn != LightningTurn)
                {
                    ActiveTurn.Angles += ActiveTurn.Step;
                }
            }

            base.StepMotion();
        }

        public override void StepPicture()
        {
            StepLightning();
            if (Stage.Script.CameraNumber == DranCamera)
            {
                SetScale(SmallBat, SmallBatScale);
                SetScale(LastSmallBat, SmallBatScale);
            }

            base.StepPicture();
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            Stage.Lighting = FlashedLighting;
            Stage.ApplyFog(null, 0f);
            for (int A = 0; A < ActorCount; ++A)
            {
                if (IsActorShown(A))
                {
                    Stage.DrawActor(ArrayActor[A]);
                }
            }

            Stage.Lighting = SceneLighting;
            Stage.ApplyFog(Config, Config.FogFar);
            Sky.Position = Stage.Camera.Eye;
            Stage.DrawPlace(Sky, new Vector3(SkyAmbient), FullAlpha);
            Stage.DrawPlace(Castle, Config.Lighting.Ambient, FullAlpha);
            Stage.ApplyFog(null, 0f);
            DrawFires();
            DrawBlur();
        }

        protected override string GetFrameName(int ActorIndex)
        {
            return ArrayFrameName[ActorIndex];
        }

        protected override bool IsActorHung(int ActorIndex)
        {
            return true;
        }

        private void SetScale(int ActorIndex, float Scale)
        {
            if (ArrayActor[ActorIndex] != null)
            {
                ArrayActor[ActorIndex].Character.Scale = new Vector3(Scale);
            }
        }

        /// <summary>
        /// A flash now and then, and one once the first shot is under way. Each light in turn is no darker than the flash, which falls by 2 between
        /// them.
        /// </summary>
        private void StepLightning()
        {
            Thunder = 0;
            if (Stage.Randomizer.Next(FlashOdds) == 0)
            {
                StartFlash(FirstThunder + Stage.Randomizer.Next(ThunderCount));
            }

            if (!IsFirstFlashDone && Stage.Script.CameraNumber == 0 && Stage.Camera.Frame > FirstFlashFrame)
            {
                IsFirstFlashDone = true;
                StartFlash(ThunderClap);
            }

            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                Vector3 LeastColor = new Vector3(Flash);
                FlashedLighting.ArrayLightColor[L] = Vector3.Max(CharacterLighting.ArrayLightColor[L], LeastColor);
                SceneLighting.ArrayLightColor[L] = Vector3.Max(Config.Lighting.ArrayLightColor[L], LeastColor);
                if (Flash > FlashFall)
                {
                    Flash -= FlashFall;
                }
            }

            if (LightningTicks > 0)
            {
                --LightningTicks;
                Sky.ListHiddenNode.Clear();
            }
            else
            {
                HideLightning();
                LightningTurn.Step.X = Stage.Randomizer.Next(LightningTurnRange) / (float)LightningTurnRange;
                LightningTurn.Angles += LightningTurn.Step;
            }
        }

        private void StartFlash(int NewThunder)
        {
            Flash = FlashLevel;
            LightningTicks = FlashTicks;
            Thunder = NewThunder;
        }

        private void HideLightning()
        {
            if (LightningNode.Length > 0 && Sky.ListHiddenNode.Count == 0)
            {
                Sky.ListHiddenNode.Add(LightningNode);
            }
        }
    }
}
