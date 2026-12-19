using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Toan taking an Atla (BtAtraGetShort_Init and BtAtraGetShort_Loop): the ball goes, Toan stands at its place unturned and plays his Atla
    /// motion (46, base2.cfg of c01d_ex00.chr) while saget.chr (dun/effect) plays its motion once from frame 30 to 130 at 0.4 a tick
    /// (SetMotion(0, 6) holds its last frame) and carries the camera along its "cam" and "int" frames. Its "light01" frame lights Toan
    /// (light 4 of the floor's lights), brighter as the scene starts. Special sound 1 plays near frame 53; from frame 129.5 the Atla's
    /// message shows and Toan holds his last frame (motion 47). Once the message board is up, OK or cancel fades the screen out, then in, and
    /// Toan stands free where the ball was, turned around. Monsters, effects, the other balls, Toan's shadow and the mini map are hidden.
    /// </summary>
    public class DungeonAtlaScene
    {
        public enum SceneStates { None, Rising, Shown, FadingOut }

        public const string EffectModelPath = "dun/effect/saget";
        public const int PickupMotion = 46;
        public const int PickupHeldMotion = 47;
        public const int PickupSoundSpecial = 1;

        /// <summary>
        /// Only Toan can take an Atla (CHARA_TOAN); the others are told so for 0x5A ticks.
        /// </summary>
        public const int ToanNumber = 0;
        public const int RefusalTicks = 0x5A;

        private const string CameraFrameName = "cam";
        private const string LookAtFrameName = "int";
        private const string LightFrameName = "light01";
        private const float FirstFrame = 30f;
        private const float LastFrame = 130f;
        private const float FrameStep = 0.4f;
        private const float HoldMargin = 0.01f;
        private const float SoundStart = 53f;
        private const float SoundEnd = 54f;
        private const float MessageFrame = 129.5f;

        /// <summary>
        /// The export plays both motions at the game's pace: 0.4 a tick at 60 ticks a second.
        /// </summary>
        private const float FramesPerSecond = 24f;

        /// <summary>
        /// atraGetStatusRate gains 2 a tick up to 256, the message board 4 a tick up to 128, and the fade 8 a tick both ways (DispFade).
        /// </summary>
        private const float StatusRateStep = 2f;
        private const float StatusRateFull = 256f;
        private const float BoardRateStep = 4f;
        private const float BoardRateFull = 128f;
        private const float FadeStep = 8f;
        private const float FullFade = 128f;

        /// <summary>
        /// The light falls on Toan from 12 above his feet, at 5 * 100 over its squared distance (no nearer than 10), in this colour times the
        /// status rate.
        /// </summary>
        private const float LightHeight = 12f;
        private const float LightPower = 500f;
        private const float LightNearest = 10f;
        private const int LightNumber = 4;

        private static readonly Vector3 LightColor;

        public SceneStates State;
        public DungeonAtlaBall Ball;

        /// <summary>
        /// The name AtraGetMes gives the Atla taken.
        /// </summary>
        public string AtlaName;

        /// <summary>
        /// The frame the effect and Toan show.
        /// </summary>
        public float Frame;

        /// <summary>
        /// DispFade's darkness, from 0 to 128; it keeps fading in once the scene is over.
        /// </summary>
        public float FadeLevel;

        private readonly CharacterModel EffectModel;
        private float StatusRate;
        private float BoardRate;
        private bool IsFadingIn;

        static DungeonAtlaScene()
        {
            LightColor = new Vector3(0.8359375f, 0.9765625f, 0.66015625f);
        }

        public DungeonAtlaScene(CharacterModel EffectModel)
        {
            this.EffectModel = EffectModel;
            State = SceneStates.None;
            AtlaName = string.Empty;
        }

        public bool IsPlaying
        {
            get
            {
                return State != SceneStates.None;
            }
        }

        /// <summary>
        /// Whether OK or cancel would end the scene: the message board is up (atraGetMsgBordRate at 128).
        /// </summary>
        public bool IsWaitingForKey
        {
            get
            {
                return State == SceneStates.Shown && BoardRate >= BoardRateFull;
            }
        }

        public void Start(DungeonAtlaBall TakenBall, string TakenAtlaName)
        {
            State = SceneStates.Rising;
            Ball = TakenBall;
            AtlaName = TakenAtlaName;
            Frame = FirstFrame;
            StatusRate = 0f;
            BoardRate = 0f;
            IsFadingIn = false;
        }

        /// <summary>
        /// One tick of the scene. True on the tick the Atla's message shows.
        /// </summary>
        public bool Update(DungeonSounds Sounds, bool IsKeyPressed)
        {
            UpdateFade();
            if (State == SceneStates.Rising)
            {
                if (StatusRate < StatusRateFull)
                {
                    StatusRate += StatusRateStep;
                }

                if (Frame >= SoundStart && Frame < SoundEnd)
                {
                    Sounds.PlaySpecial(PickupSoundSpecial);
                }

                bool IsMessageShown = Frame >= MessageFrame;
                if (IsMessageShown)
                {
                    State = SceneStates.Shown;
                }

                StepFrame();
                return IsMessageShown;
            }

            StepFrame();
            if (State == SceneStates.Shown)
            {
                if (BoardRate < BoardRateFull)
                {
                    BoardRate += BoardRateStep;
                }
                else if (IsKeyPressed)
                {
                    State = SceneStates.FadingOut;
                    FadeLevel = 0f;
                }
            }

            return false;
        }

        /// <summary>
        /// The fade out reached full: the fade in starts and the scene is over (the fade goes on by itself).
        /// </summary>
        public bool IsFadedOut
        {
            get
            {
                return State == SceneStates.FadingOut && FadeLevel >= FullFade;
            }
        }

        public void Finish()
        {
            State = SceneStates.None;
            Ball = null;
            AtlaName = string.Empty;
            IsFadingIn = true;
        }

        /// <summary>
        /// The fade in after the scene, while no scene darkens the screen.
        /// </summary>
        public void UpdateFade()
        {
            if (State == SceneStates.FadingOut)
            {
                FadeLevel = Math.Min(FullFade, FadeLevel + FadeStep);
            }
            else if (IsFadingIn)
            {
                FadeLevel = Math.Max(0f, FadeLevel - FadeStep);
                IsFadingIn = FadeLevel > 0f;
            }
        }

        public int GetPlayerMotion()
        {
            if (State == SceneStates.Rising)
            {
                return PickupMotion;
            }

            return PickupHeldMotion;
        }

        public float GetPlayerMotionSeconds()
        {
            if (State == SceneStates.Rising)
            {
                return GetSeconds();
            }

            return 0f;
        }

        /// <summary>
        /// The motion camera: the eye at the effect's "cam" frame, looking at its "int" frame, the effect standing at the ball unturned.
        /// </summary>
        public bool GetCameraPass(out Vector3 Eye, out Vector3 LookAt)
        {
            Eye = Vector3.Zero;
            LookAt = Vector3.Zero;
            if (EffectModel == null || !EffectModel.HasNode(CameraFrameName) || !EffectModel.HasNode(LookAtFrameName))
            {
                return false;
            }

            Matrix EffectWorld = PoseEffect();
            Eye = Vector3.Transform(Vector3.Zero, EffectModel.GetNodeMatrix(CameraFrameName) * EffectWorld);
            LookAt = Vector3.Transform(Vector3.Zero, EffectModel.GetNodeMatrix(LookAtFrameName) * EffectWorld);
            return true;
        }

        /// <summary>
        /// The floor's lights with light 4 coming from the effect's "light01" frame toward Toan (MGSetPLight while atraGetStatus is set).
        /// </summary>
        public DungeonLighting GetPlayerLighting(DungeonLighting FloorLighting, Vector3 PlayerPosition)
        {
            if (EffectModel == null || !EffectModel.HasNode(LightFrameName))
            {
                return FloorLighting;
            }

            DungeonLighting SceneLighting = new DungeonLighting();
            SceneLighting.Ambient = FloorLighting.Ambient;
            SceneLighting.BrightRate = FloorLighting.BrightRate;
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                SceneLighting.ArrayLightDirection[L] = FloorLighting.ArrayLightDirection[L];
                SceneLighting.ArrayLightColor[L] = FloorLighting.ArrayLightColor[L];
            }

            Vector3 LightPosition = Vector3.Transform(Vector3.Zero, EffectModel.GetNodeMatrix(LightFrameName) * PoseEffect());
            Vector3 Towards = LightPosition - (PlayerPosition + new Vector3(0f, LightHeight, 0f));
            float Distance = Math.Max(LightNearest, Towards.Length());
            float Power = LightPower / (Distance * Distance);
            SceneLighting.SetLight(LightNumber, Towards, LightColor * StatusRate * Power);
            return SceneLighting;
        }

        /// <summary>
        /// The effect at the ball, drawn with its own colours.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            if (EffectModel == null || !IsPlaying)
            {
                return;
            }

            Matrix EffectWorld = PoseEffect();
            EffectModel.SetUnlit();
            EffectModel.Draw(g, gameTime, ModelEffect, View, Projection, EffectWorld, 1f);
        }

        private Matrix PoseEffect()
        {
            EffectModel.Pose(0, GetSeconds(), false);
            return Matrix.CreateTranslation(Ball.Position);
        }

        private float GetSeconds()
        {
            return (Frame - FirstFrame) / FramesPerSecond;
        }

        /// <summary>
        /// The motion steps 0.4 a frame until the next step would pass its end, where it holds.
        /// </summary>
        private void StepFrame()
        {
            if (Frame + FrameStep + HoldMargin < LastFrame)
            {
                Frame += FrameStep;
            }
        }
    }
}
