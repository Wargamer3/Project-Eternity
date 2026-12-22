using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The victory of event 1500 once a floor has no monster left (func_1c8c0 for Max, func_1ded8 for Monica, func_1f5a4 for the monster form):
    /// the camera comes down in front of the character, who takes its victory pose to the jingle while the words fall into place, then says its line.
    /// </summary>
    public class ActionFloorClear
    {
        private const string PoseMotion = "\u52DD\u5229\u306E\u30DD\u30FC\u30BA";
        private const string PoseLoopMotion = "\u52DD\u5229\u306E\u30DD\u30FC\u30BAL";
        private const string AfterMotion = "\u4F59\u97FB";
        private const string AfterLoopMotion = "\u4F59\u97FBL";
        private const float FacingOffset = 0.4f;

        private const float CharacterLift = 16f;
        private const float CharacterSpeed = 14f;
        private const float CharacterHeight = -4f;
        private const float CharacterDistance = 48f;
        private const float MonsterLift = 20f;
        private const float MonsterSpeed = 16f;
        private const float MonsterHeight = 10f;
        private const float MonsterDistance = 64f;
        private const int MonsterTurnTicks = 10;

        private const int WordsTicks = 60;
        private const int WordsMoveTick = 90;
        private const int WordsMoveTicks = 20;
        private const int VoiceEndWait = 20;
        private const int MonsterEndTick = 160;
        private const float WordsStartScale = 5f;
        private const float WordsWidth = 512f;
        private const float WordsHeight = 64f;
        private const float WordsX = 256f;
        private const float WordsY = 206f;
        private const float WordsEndX = 154f;
        private const float WordsEndY = 370f;

        private const int VoiceHeaderBytes = 44;
        private const double VoiceBytesPerSecond = 96000.0;

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D WordsSheet;
        private readonly List<string> ListNextMotion;
        private ActionCharacter Character;
        private GridFloorCamera Camera;
        private ActionSounds Sounds;
        private bool IsMonster;
        private Vector3 FollowPoint;
        private float StartFacing;
        private float FacingTurn;
        private int Ticks;
        private int EndTick;

        public ActionFloorClear(BrightSky2Interface Interface, Texture2D WordsSheet)
        {
            this.Interface = Interface;
            this.WordsSheet = WordsSheet;
            ListNextMotion = new List<string>();
        }

        /// <summary>
        /// The scene's first frame: the character turned to 0.4 beside the camera, the pose started. Its line's length says how long it lasts.
        /// </summary>
        public void Start(ActionCharacter Character, GridFloorCamera Camera, ActionSounds Sounds)
        {
            this.Character = Character;
            this.Camera = Camera;
            this.Sounds = Sounds;
            Ticks = 0;
            IsMonster = Character.Character.Number == ActionCharacter.CharacterMonster;
            ListNextMotion.Clear();
            Vector3 ToCamera = Camera.Position - Character.Position;
            float CameraAngle = (float)Math.Atan2(ToCamera.X, ToCamera.Z);
            StartFacing = Character.Facing;
            FacingTurn = MathHelper.WrapAngle(CameraAngle - StartFacing);
            if (IsMonster)
            {
                FollowPoint = Character.Position + new Vector3(0f, MonsterLift, 0f);
                EndTick = MonsterEndTick;
                return;
            }

            FollowPoint = Character.Position + new Vector3(0f, CharacterLift, 0f);
            Character.Facing = MathHelper.WrapAngle(CameraAngle + FacingOffset);
            Character.Motion.SetMotion(PoseMotion, ActionMotion.Restart | ActionMotion.Hold);
            ListNextMotion.Add(PoseLoopMotion);
            if (Character.Character.Number == ActionCharacter.CharacterMonica)
            {
                ListNextMotion.Add(AfterMotion);
                ListNextMotion.Add(AfterLoopMotion);
            }

            EndTick = WordsMoveTick + GetVoiceTicks() + VoiceEndWait;
        }

        private int GetVoiceTicks()
        {
            string VoicePath = BrightSky2Content.GetSoundPath(BrightSky2Content.FloorClearVoiceBank, Character.Character.Number);
            if (!File.Exists(VoicePath))
            {
                return 0;
            }

            long DataBytes = Math.Max(0L, new FileInfo(VoicePath).Length - VoiceHeaderBytes);
            return (int)Math.Ceiling(DataBytes * ActionCharacter.TicksPerSecond / VoiceBytesPerSecond);
        }

        /// <summary>
        /// One of the script's frames. Returns true once the scene is over, or when it is skipped.
        /// </summary>
        public bool Step(bool IsSkipped)
        {
            if (IsSkipped)
            {
                return true;
            }

            ++Ticks;
            if (IsMonster)
            {
                Character.Facing = MathHelper.WrapAngle(StartFacing + FacingTurn * Math.Min(1f, Ticks / (float)MonsterTurnTicks));
                Camera.FollowEvent(FollowPoint, MonsterDistance, MonsterHeight, MonsterSpeed);
            }
            else
            {
                Camera.FollowEvent(FollowPoint, CharacterDistance, CharacterHeight, CharacterSpeed);
                if (Ticks == WordsMoveTick)
                {
                    Sounds.Play(BrightSky2Content.FloorClearVoiceBank, Character.Character.Number);
                }
            }

            Character.Motion.NormalDrive();
            if (ListNextMotion.Count > 0 && Character.Motion.Status != ActionMotion.StatusBlend && Character.Motion.CheckMotionEnd())
            {
                int Flags = ActionMotion.Restart;
                if (ListNextMotion.Count > 1)
                {
                    Flags |= ActionMotion.Hold;
                }

                Character.Motion.SetMotion(ListNextMotion[0], Flags);
                ListNextMotion.RemoveAt(0);
            }

            return Ticks >= EndTick;
        }

        /// <summary>
        /// The line stops with the scene (_SND_SE_ALL_STOP(7)).
        /// </summary>
        public void End()
        {
            if (!IsMonster)
            {
                Sounds.Stop(BrightSky2Content.FloorClearVoiceBank, Character.Character.Number);
            }
        }

        /// <summary>
        /// The words: from 5 times their size to their own while they appear, then down to the bottom left.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (WordsSheet == null)
            {
                return;
            }

            float ShowRate = Math.Min(1f, Ticks / (float)WordsTicks);
            float MoveRate = MathHelper.Clamp((Ticks - WordsMoveTick) / (float)WordsMoveTicks, 0f, 1f);
            float Scale = MathHelper.Lerp(WordsStartScale, 1f, ShowRate);
            Vector2 Center = Vector2.Lerp(new Vector2(WordsX, WordsY), new Vector2(WordsEndX, WordsEndY), MoveRate);
            Vector2 Size = new Vector2(WordsWidth * Scale, WordsHeight * Scale);
            Rectangle WordsPlace = new Rectangle((int)(Center.X - Size.X * 0.5f), (int)(Center.Y - Size.Y * 0.5f), (int)Size.X, (int)Size.Y);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            g.Draw(WordsSheet, WordsPlace, new Rectangle(0, 0, (int)WordsWidth, (int)WordsHeight), BrightSkyInterface.GetAlpha((int)(128f * ShowRate)));
            g.End();
        }
    }
}
