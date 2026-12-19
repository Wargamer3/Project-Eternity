using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A treasure box opening (BtGetTreasureboxSmall and BtGetTreasureboxBig): Toan stands at the box and plays his item-get motion while the
    /// box's opening model lifts its lid, the light model shines and carries the camera along its "cam" and "int" frames, and the item grows
    /// above the box. All four models run frames 10 to 80 at half a frame a tick (MOTION_INFO {10, 80, 0.5}); at frame 79 they stop, the item's
    /// message shows and the next OK takes it. A refused box only lifts its lid a little until OK. Every box of the floor is hidden while a box
    /// opens: only the opening model is drawn at its place.
    /// </summary>
    public class DungeonBoxScene
    {
        public enum SceneStates { None, Opening, Opened, Refused }

        /// <summary>
        /// The pack of the light and camera models (igetfx, igetfxb) and of the "!" marker (bic).
        /// </summary>
        public const string EffectPackPath = "dun/pack/maindat.pac";
        public const string SmallOpenModelName = "d01i02m.mds";
        public const string LargeOpenModelName = "d01i01m.mds";
        public const string SmallLightModelName = "igetfx.mds";
        public const string LargeLightModelName = "igetfxb.mds";

        /// <summary>
        /// Toan's item-get motions, from his extended pack (c01d_ex00.chr): 42 and 44 play frames 10 to 80, 43 and 45 hold frame 80.
        /// </summary>
        public const int SmallOpenMotion = 42;
        public const int SmallOpenedMotion = 43;
        public const int LargeOpenMotion = 44;
        public const int LargeOpenedMotion = 45;

        /// <summary>
        /// After the item is taken, Toan steps 10 in front of the box and turns to face it.
        /// </summary>
        public const float StepAfterOpening = 10f;

        /// <summary>
        /// lid_angle: a refused box shows its lid at -20 degrees until OK puts it back, an opened box keeps it at -30.
        /// </summary>
        public const float RefusedLidAngle = -20f;
        public const float OpenedLidAngle = -30f;

        private const string CameraFrameName = "cam";
        private const string LookAtFrameName = "int";
        private const float FirstFrame = 10f;
        private const float LastFrame = 79f;
        private const float FrameStep = 0.5f;

        /// <summary>
        /// The export keeps the box and light motions from frame 0 at half a frame a tick, and Toan's from frame 10.
        /// </summary>
        private const float FramesPerSecond = 30f;

        /// <summary>
        /// The box's sound and the fanfare: twice for a small box (frames 19.5 and 20), once for a large one (frame 14.5).
        /// </summary>
        private const float SmallSoundStart = 19f;
        private const float SmallSoundEnd = 20.4f;
        private const float LargeSoundStart = 14f;
        private const float LargeSoundEnd = 15f;

        /// <summary>
        /// The item grows from frame 50 to 55, a fifth of its scale a frame, from the 0.01 it starts at.
        /// </summary>
        private const float GrowStart = 50f;
        private const float GrowEnd = 55f;
        private const float StartScale = 0.01f;

        /// <summary>
        /// The item bobs by the sine of a phase that starts at -pi and gains 6 degrees a tick: 0.5 high above a small box, 0.03 above a large one.
        /// </summary>
        private const float BobStep = 0.10471976f;
        private const float SmallBob = 0.5f;
        private const float LargeBob = 0.03f;

        private static readonly Vector3 SmallItemOffset;
        private static readonly Vector3 LargeItemOffset;

        public SceneStates State;
        public DungeonTreasureBox Box;

        /// <summary>
        /// The frame the box, light and Toan show.
        /// </summary>
        public float Frame;

        private readonly CharacterModel SmallOpenModel;
        private readonly CharacterModel LargeOpenModel;
        private readonly CharacterModel SmallLightModel;
        private readonly CharacterModel LargeLightModel;
        private CharacterModel ItemModel;
        private Matrix ItemRotation;
        private Vector3 ItemPosition;
        private float ItemFullScale;
        private float ItemScale;
        private float BobPhase;

        static DungeonBoxScene()
        {
            SmallItemOffset = new Vector3(0f, 13f, 0f);
            LargeItemOffset = new Vector3(-5f, 13f, 0f);
        }

        public DungeonBoxScene(CharacterModel SmallOpenModel, CharacterModel LargeOpenModel, CharacterModel SmallLightModel, CharacterModel LargeLightModel)
        {
            this.SmallOpenModel = SmallOpenModel;
            this.LargeOpenModel = LargeOpenModel;
            this.SmallLightModel = SmallLightModel;
            this.LargeLightModel = LargeLightModel;
            State = SceneStates.None;
        }

        public bool IsPlaying
        {
            get
            {
                return State != SceneStates.None;
            }
        }

        /// <summary>
        /// Whether the opening model stands in for every box (itemOpenSmallFlag or itemOpenBigFlag set).
        /// </summary>
        public bool HidesBoxes
        {
            get
            {
                return State == SceneStates.Opening || State == SceneStates.Opened;
            }
        }

        /// <summary>
        /// A box Toan cannot take from: its sound, the lid ajar until OK. The box can be opened again later.
        /// </summary>
        public void StartRefusal(DungeonTreasureBox RefusedBox, DungeonSounds Sounds)
        {
            State = SceneStates.Refused;
            Box = RefusedBox;
            Box.LidAngle = RefusedLidAngle;
            if (Box.Kind == DungeonTreasureBox.BoxKinds.Large)
            {
                Sounds.Play(DungeonSoundNumbers.LargeBoxOpen);
            }
            else
            {
                Sounds.Play(DungeonSoundNumbers.SmallBoxOpen);
            }
        }

        /// <summary>
        /// Opens the box for good: its event goes away and its lid stays open. ItemModel is drawn above the box, turned by ItemRotation and moved
        /// by ItemShift from the box's item point, up to ItemFullScale; null shows no item.
        /// </summary>
        public void Start(DungeonTreasureBox OpenedBox, CharacterModel ItemModel, Matrix ItemRotation, Vector3 ItemShift, float ItemFullScale)
        {
            State = SceneStates.Opening;
            Box = OpenedBox;
            Box.HasEvent = false;
            Box.IsClosed = false;
            Box.LidAngle = OpenedLidAngle;
            Frame = FirstFrame;
            this.ItemModel = ItemModel;
            this.ItemRotation = ItemRotation;
            this.ItemFullScale = ItemFullScale;
            ItemScale = StartScale;
            BobPhase = -MathHelper.Pi;

            ItemPosition = Box.Position + SmallItemOffset + ItemShift;
            if (Box.Kind == DungeonTreasureBox.BoxKinds.Large)
            {
                ItemPosition = Box.Position + LargeItemOffset + ItemShift;
            }
        }

        /// <summary>
        /// One tick of the opening. True on the tick the models stop at frame 79, when the item's message shows.
        /// </summary>
        public bool Update(DungeonSounds Sounds)
        {
            BobPhase += BobStep;
            if (State != SceneStates.Opening)
            {
                return false;
            }

            Frame += FrameStep;
            float SoundStart = SmallSoundStart;
            float SoundEnd = SmallSoundEnd;
            int BoxSound = DungeonSoundNumbers.SmallBoxOpen;
            if (Box.Kind == DungeonTreasureBox.BoxKinds.Large)
            {
                SoundStart = LargeSoundStart;
                SoundEnd = LargeSoundEnd;
                BoxSound = DungeonSoundNumbers.LargeBoxOpen;
            }

            if (Frame > SoundStart && Frame < SoundEnd)
            {
                Sounds.Play(BoxSound);
                Sounds.PlaySpecial(DungeonSoundNumbers.BoxItemSpecial);
            }

            if (Frame > GrowStart && Frame <= GrowEnd)
            {
                ItemScale = ItemFullScale / (GrowEnd - GrowStart) * (Frame - GrowStart);
            }

            if (Frame >= LastFrame)
            {
                Frame = LastFrame;
                State = SceneStates.Opened;
                return true;
            }

            return false;
        }

        public void Finish()
        {
            State = SceneStates.None;
            Box = null;
            ItemModel = null;
        }

        /// <summary>
        /// Toan's motion for the scene: the item-get motion until frame 79, then the one holding its last frame.
        /// </summary>
        public int GetPlayerMotion()
        {
            bool IsLarge = Box.Kind == DungeonTreasureBox.BoxKinds.Large;
            if (State == SceneStates.Opened)
            {
                if (IsLarge)
                {
                    return LargeOpenedMotion;
                }

                return SmallOpenedMotion;
            }

            if (IsLarge)
            {
                return LargeOpenMotion;
            }

            return SmallOpenMotion;
        }

        public float GetPlayerMotionSeconds()
        {
            if (State == SceneStates.Opened)
            {
                return 0f;
            }

            return (Frame - FirstFrame) / FramesPerSecond;
        }

        /// <summary>
        /// setCameraPassData: the eye at the light model's "cam" frame, looking at its "int" frame, the model standing at the box unturned.
        /// False when the light model has no such frames.
        /// </summary>
        public bool GetCameraPass(out Vector3 Eye, out Vector3 LookAt)
        {
            Eye = Vector3.Zero;
            LookAt = Vector3.Zero;
            CharacterModel LightModel = GetLightModel();
            if (LightModel == null || !LightModel.HasNode(CameraFrameName) || !LightModel.HasNode(LookAtFrameName))
            {
                return false;
            }

            LightModel.Pose(0, Frame / FramesPerSecond, false);
            Matrix BoxWorld = Matrix.CreateTranslation(Box.Position);
            Eye = Vector3.Transform(Vector3.Zero, LightModel.GetNodeMatrix(CameraFrameName) * BoxWorld);
            LookAt = Vector3.Transform(Vector3.Zero, LightModel.GetNodeMatrix(LookAtFrameName) * BoxWorld);
            return true;
        }

        /// <summary>
        /// The opening model and the light at the box, then the item bobbing above it.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (!HidesBoxes)
            {
                return;
            }

            Matrix BoxWorld = Matrix.CreateTranslation(Box.Position);
            CharacterModel OpenModel = SmallOpenModel;
            float Bob = SmallBob;
            if (Box.Kind == DungeonTreasureBox.BoxKinds.Large)
            {
                OpenModel = LargeOpenModel;
                Bob = LargeBob;
            }

            if (OpenModel != null)
            {
                OpenModel.Pose(0, Frame / FramesPerSecond, false);
                OpenModel.SetLighting(Lighting, Lighting.Ambient, BoxWorld);
                OpenModel.Draw(g, gameTime, ModelEffect, View, Projection, BoxWorld, 1f);
                OpenModel.SetUnlit();
            }

            CharacterModel LightModel = GetLightModel();
            if (LightModel != null)
            {
                LightModel.Pose(0, Frame / FramesPerSecond, false);
                LightModel.SetUnlit();
                LightModel.Draw(g, gameTime, ModelEffect, View, Projection, BoxWorld, 1f);
            }

            if (ItemModel != null && ItemScale > StartScale)
            {
                Matrix ItemWorld = Matrix.CreateScale(ItemScale) * ItemRotation
                    * Matrix.CreateTranslation(ItemPosition + new Vector3(0f, Bob * (float)Math.Sin(BobPhase), 0f));

                ItemModel.Pose(0, 0f, false);
                ItemModel.SetLighting(Lighting, Lighting.Ambient, ItemWorld);
                ItemModel.Draw(g, gameTime, ModelEffect, View, Projection, ItemWorld, 1f);
                ItemModel.SetUnlit();
            }
        }

        private CharacterModel GetLightModel()
        {
            if (Box.Kind == DungeonTreasureBox.BoxKinds.Large)
            {
                return LargeLightModel;
            }

            return SmallLightModel;
        }
    }
}
