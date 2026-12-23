using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The shopkeeper of a shop menu (MenuCharaFrame and ShopModelMsgFunc): its model stands at the shop's place, turning 0.1 radian a tick
    /// toward the menu camera, which stands at (0, 0, 30) looking toward -Z through a projection of 800. Idle, it plays motion 0; after 320
    /// ticks without a press, or whenever the shop asks something, it talks (motion 3) in a balloon (CommonMenuMes3: 30 letters of 12 by 20,
    /// 3 lines, the bottom middle place, its tail at the keeper's point 2 left and 0.85 of its body height up) the line of shopman.bin the shop
    /// is on. A press while shopping silences it. The balloon only shows once the model has been drawn four ticks.
    /// </summary>
    public class ShopKeeper
    {
        public const int IdleMotion = 0;
        public const int TalkMotion = 3;
        public const int NoMessage = -1;
        public const float CameraDistance = 30f;
        public const float Projection = 800f;
        public const int MenuScreenWidth = 640;
        public const int MenuScreenHeight = 448;
        public const int LetterWidth = 12;

        private const int IdleTalkTicks = 0x140;
        private const int DrawDelayTicks = 4;
        private const float TurnStep = 0.1f;
        private const float PointShiftX = 2f;
        private const float PointHeight = 0.85f;

        public readonly MessageBubble Bubble;
        public readonly DungeonEventWindow Window;
        public DungeonEventCharacter Character;
        public Vector3 Position;
        public Vector3 Rotation;
        public float Scale;

        /// <summary>
        /// msg_mode: talking, or idle until the next pause.
        /// </summary>
        public bool IsTalking;
        public int IdleTicks;
        public int MessageNumber;
        public int DrawDelay;
        public int Motion;

        /// <summary>
        /// The party's names by character number, which the keeper calls the player by.
        /// </summary>
        public string[] ArrayCharacterName;
        private byte[] ArrayMessage;

        public ShopKeeper(Random Randomizer)
        {
            Bubble = new MessageBubble(Randomizer);
            Bubble.LetterWidth = LetterWidth;
            Bubble.AutoPlace = MessageBubble.AutoPlaceBottom;
            Bubble.IsTailOn = true;
            Window = new DungeonEventWindow();
            Character = null;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = 1f;
            IsTalking = false;
            IdleTicks = 0;
            MessageNumber = NoMessage;
            DrawDelay = 0;
            Motion = IdleMotion;
            ArrayCharacterName = new string[0];
            ArrayMessage = null;
        }

        /// <summary>
        /// ShopPersonBuild: the keeper stands at its place in motion 3, and greets.
        /// </summary>
        public void Open(DungeonEventCharacter Character, byte[] ArrayMessage, Vector3 Position, Vector3 Rotation, float Scale)
        {
            this.Character = Character;
            this.ArrayMessage = ArrayMessage;
            this.Position = Position;
            this.Rotation = Rotation;
            this.Scale = Scale;
            IdleTicks = 0;
            MessageNumber = NoMessage;
            DrawDelay = 0;
            Motion = TalkMotion;
            Window.Close();
            StartTalking();
        }

        public void Close()
        {
            Character = null;
            Window.Close();
            IsTalking = false;
        }

        /// <summary>
        /// SetItemShopTalkMode(..., SHOP_MSG_TALKING): the balloon is made again with the shop's line.
        /// </summary>
        public void StartTalking()
        {
            IsTalking = true;
            MessageNumber = NoMessage;
        }

        /// <summary>
        /// SetItemShopTalkMode(..., SHOP_MSG_IDLE).
        /// </summary>
        public void StopTalking()
        {
            IsTalking = false;
        }

        /// <summary>
        /// The menu camera's view and projection: projection 800 over the 640 by 448 menu screen, which the lines under it carry on.
        /// </summary>
        public static Matrix GetView()
        {
            return Matrix.CreateLookAt(new Vector3(0f, 0f, CameraDistance), new Vector3(0f, 0f, -CameraDistance), Vector3.Up);
        }

        public static Matrix GetProjection()
        {
            float HalfWidth = MenuScreenWidth / 2f / Projection;
            float Top = MenuScreenHeight / 2f / Projection;
            float Bottom = Top - BrightSkyInterface.ScreenHeight / Projection;
            return Matrix.CreatePerspectiveOffCenter(-HalfWidth, HalfWidth, Bottom, Top, 1f, 1000f);
        }

        /// <summary>
        /// A ShopModelMsgFunc tick: the line shown (LineNumber of shopman.bin), whether any button was pressed, whether Circle or Cross was
        /// (which makes the line again), whether the shop is just shopping and whether it fades.
        /// </summary>
        public void Update(int LineNumber, bool IsAnyInput, bool IsPagePressed, bool IsShopping, bool IsFading)
        {
            if (Character == null)
            {
                return;
            }

            if (DrawDelay < DrawDelayTicks)
            {
                ++DrawDelay;
            }

            Vector3 Away = Position - new Vector3(0f, 0f, CameraDistance);
            Rotation.Y = GeoramaEditor.StepAngle(Rotation.Y, (float)Math.Atan2(-Away.X, -Away.Z), TurnStep);

            int NewMotion = Motion;
            if (!IsTalking)
            {
                NewMotion = IdleMotion;
                if (IsAnyInput)
                {
                    IdleTicks = 0;
                }
                else
                {
                    ++IdleTicks;
                }

                if (IdleTicks >= IdleTalkTicks)
                {
                    StartTalking();
                    NewMotion = TalkMotion;
                }
            }
            else if (IsShopping && IsAnyInput)
            {
                IsTalking = false;
                IdleTicks = 0;
                NewMotion = IdleMotion;
                Window.Close();
            }
            else
            {
                NewMotion = TalkMotion;
            }

            if (IsTalking)
            {
                if (LineNumber != MessageNumber || IsPagePressed)
                {
                    MessageNumber = LineNumber;
                    OpenLine();
                    NewMotion = TalkMotion;
                }

                if (!IsFading)
                {
                    Bubble.Step();
                    if (Bubble.IsGrown)
                    {
                        Window.Update();
                    }
                }
            }

            if (!IsTalking || !Window.IsOpen)
            {
                NewMotion = IdleMotion;
            }
            else if (!Bubble.IsGrown || !Window.IsPageShown)
            {
                NewMotion = TalkMotion;
            }

            Motion = NewMotion;
            Character.Position = Position;
            Character.Rotation = Rotation;
            Character.Scale = new Vector3(Scale);
            Character.SetMotion(Motion, false, false);
            Character.Step();
        }

        private void OpenLine()
        {
            short[] ArrayCode = null;
            if (ArrayMessage != null)
            {
                ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, MessageNumber);
            }

            if (ArrayCode == null)
            {
                Window.Close();
                return;
            }

            Window.Open(new DungeonEventMessage(ArrayCode, string.Empty, ArrayCharacterName));
            int Columns;
            int Rows;
            Window.GetTextSize(out Columns, out Rows);
            Bubble.Open(Columns, Rows);
        }

        /// <summary>
        /// SetShopTalkMsgPos: the balloon placed for the keeper's point on the menu screen.
        /// </summary>
        public void PlaceBubble()
        {
            if (Character == null)
            {
                return;
            }

            Vector3 Point = Position + new Vector3(-PointShiftX, PointHeight * Character.Definition.BodyHeight * Scale, 0f);
            Vector4 Clip = Vector4.Transform(new Vector4(Point, 1f), GetView() * GetProjection());
            if (Clip.W <= 0f)
            {
                return;
            }

            int X = (int)((Clip.X / Clip.W + 1f) * 0.5f * BrightSkyInterface.ScreenWidth);
            int Y = (int)((1f - Clip.Y / Clip.W) * 0.5f * BrightSkyInterface.ScreenHeight);
            Bubble.AutoSet(X, Y, X, Y);
        }

        /// <summary>
        /// Whether its balloon shows: talking, not fading, and the model drawn four ticks.
        /// </summary>
        public bool IsBubbleShown(bool IsFading)
        {
            return Character != null && IsTalking && !IsFading && DrawDelay >= DrawDelayTicks && Window.IsOpen;
        }
    }
}
