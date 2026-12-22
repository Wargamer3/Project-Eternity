using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A gate key picked up (BtGetGateKey_Init and BtGetGateKey_Loop): the player lifts the key over their head and holds it there, the camera
    /// in front of them, the monsters and effects hidden. The key's message shows once it is up, until OK or cancel.
    /// </summary>
    public class DungeonKeyScene
    {
        public enum SceneStates { None, Lifting, Holding }

        /// <summary>
        /// The "Gget In" and "Gget Loop" motions (0x22 and 0x23) every character has.
        /// </summary>
        public const int LiftMotion = 34;
        public const int HoldMotion = 35;

        /// <summary>
        /// The frame of the character the key hangs from.
        /// </summary>
        public const string HandFrame = "item";

        /// <summary>
        /// The message comes half a key before the lift's end.
        /// </summary>
        public const float LiftEndKeys = 0.5f;

        private const float LookAtHeight = 12f;
        private const float EyeHeight = 20f;
        private const float EyeDistance = 40f;

        public SceneStates State;
        public string Message;
        private CharacterModel KeyModel;
        private float LiftSeconds;
        private float MotionSeconds;

        public DungeonKeyScene()
        {
            State = SceneStates.None;
            Message = string.Empty;
        }

        public bool IsPlaying
        {
            get
            {
                return State != SceneStates.None;
            }
        }

        /// <summary>
        /// KeyModel null shows no key; LiftSeconds is how long the lift lasts before the message.
        /// </summary>
        public void Start(CharacterModel KeyModel, string Message, float LiftSeconds)
        {
            State = SceneStates.Lifting;
            this.KeyModel = KeyModel;
            this.Message = Message;
            this.LiftSeconds = LiftSeconds;
            MotionSeconds = 0f;
        }

        /// <summary>
        /// One tick; true on the one the message shows.
        /// </summary>
        public bool Update()
        {
            MotionSeconds += 1f / DungeonPlayer.TicksPerSecond;
            if (State == SceneStates.Lifting && MotionSeconds >= LiftSeconds)
            {
                State = SceneStates.Holding;
                MotionSeconds = 0f;
                return true;
            }

            return false;
        }

        public void Finish()
        {
            State = SceneStates.None;
            KeyModel = null;
        }

        public int GetPlayerMotion()
        {
            if (State == SceneStates.Holding)
            {
                return HoldMotion;
            }

            return LiftMotion;
        }

        public float GetPlayerMotionSeconds()
        {
            return MotionSeconds;
        }

        public Vector3 GetEye(Vector3 PlayerPosition, Vector3 PlayerForward)
        {
            return PlayerPosition + PlayerForward * EyeDistance + new Vector3(0f, EyeHeight, 0f);
        }

        public Vector3 GetLookAt(Vector3 PlayerPosition)
        {
            return PlayerPosition + new Vector3(0f, LookAtHeight, 0f);
        }

        /// <summary>
        /// The key in the hand; PlayerModel is posed.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            CharacterModel PlayerModel, Matrix PlayerWorld)
        {
            if (!IsPlaying || KeyModel == null || !PlayerModel.HasNode(HandFrame))
            {
                return;
            }

            Matrix KeyWorld = PlayerModel.GetNodeMatrix(HandFrame) * PlayerWorld;
            KeyModel.Pose(0, 0f, false);
            KeyModel.SetLighting(Lighting, Lighting.Ambient, KeyWorld);
            KeyModel.Draw(g, gameTime, ModelEffect, View, Projection, KeyWorld, 1f);
            KeyModel.SetUnlit();
        }
    }
}
