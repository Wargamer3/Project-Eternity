using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opening's balloon (DrawMess in game/title/opening.cpp and ClsMes): the script's message at the place it gives, its tail toward the
    /// one who speaks, for as long as the script's timer or until the player has read it. The game lays it out over 448 lines, so its heights
    /// are taken to the interface's 480.
    /// </summary>
    public class OpeningMessage
    {
        public const int ScreenLines = 448;

        /// <summary>
        /// The scenes past the ruined village keep a page until the player turns it.
        /// </summary>
        private const int LastAutoPageScene = 6;
        private const float LettersPerTick = 1f;
        private const int TailBase = 64;
        private const int TailInset = 20;
        private const int TailShareShift = 2;
        private const int TailLengthDivisor = 3;
        private const int MarginLeft = 0x10;
        private const int MarginRight = 0x270;
        private const int MarginTop = 0x10;
        private const int MarginBottom = 0x1B0;
        private const float SideLetters = 3f;
        private const float TopLines = 1.5f;
        private const int EndMarkSize = 0x10;
        private const int EndMarkBlink = 32;

        private readonly MessageBubble Bubble;
        private readonly DungeonEventWindow Window;
        private readonly byte[] ArrayMessageFile;
        private readonly string[] ArrayCharacterName;
        private int ShownNumber;
        private int PageTicks;
        private int EndMarkTicks;
        private bool IsEndMarkShown;
        private bool IsAutoPage;

        public OpeningMessage(byte[] ArrayMessageFile, string[] ArrayCharacterName, Random Randomizer)
        {
            this.ArrayMessageFile = ArrayMessageFile;
            this.ArrayCharacterName = ArrayCharacterName;
            Bubble = new MessageBubble(Randomizer);
            Window = new DungeonEventWindow();
            Window.IsPageArrowShown = false;
            ShownNumber = OpeningScript.NoMessage;
            PageTicks = 0;
            EndMarkTicks = 0;
            IsEndMarkShown = false;
            IsAutoPage = true;
        }

        public void LoadContent(GraphicsDevice g)
        {
            Bubble.LoadContent(g);
        }

        public bool IsShown
        {
            get
            {
                return ShownNumber != OpeningScript.NoMessage;
            }
        }

        /// <summary>
        /// The lines of the game's frame on the interface's.
        /// </summary>
        public static int ToScreenY(int GameY)
        {
            return GameY * BrightSkyInterface.ScreenHeight / ScreenLines;
        }

        /// <summary>
        /// WaitKeyProcess: OK turns the page, ends a message read whole, or shows the rest of the page at once.
        /// </summary>
        public void Confirm(OpeningScript Script)
        {
            if (Window.IsOpen && Window.IsWaiting)
            {
                Window.SetDrawSpeed(LettersPerTick);
                Window.NextPage();
                PageTicks = 0;
            }
            else if (!Window.IsOpen || Window.IsComplete)
            {
                Script.KeyWait = OpeningScript.NoKeyWait;
            }
            else
            {
                Window.SetDrawSpeed(0f);
            }
        }

        /// <summary>
        /// One tick of DrawMess: the timer runs down on the camera's step, held while a key is waited for.
        /// </summary>
        public void Step(OpeningScript Script, bool IsPaused)
        {
            IsAutoPage = Script.SceneNumber <= LastAutoPageScene;
            if (Script.MessageNumber == OpeningScript.NoMessage)
            {
                ShownNumber = OpeningScript.NoMessage;
                Window.Close();
                return;
            }

            bool IsNew = Script.MessageNumber != ShownNumber;
            if (!IsNew)
            {
                StepTimer(Script, IsPaused);
                if (Script.MessageNumber == OpeningScript.NoMessage)
                {
                    ShownNumber = OpeningScript.NoMessage;
                    Window.Close();
                    return;
                }
            }
            else
            {
                Open(Script);
            }

            Place(Script);
            Bubble.Step();
            if (!Bubble.IsGrown)
            {
                return;
            }

            if (Script.KeyWait == OpeningScript.NoKeyWait)
            {
                Window.SetDrawSpeed(LettersPerTick);
            }

            ++PageTicks;
            Window.Update();
            if (IsAutoPage && Window.IsWaiting && PageTicks >= Script.MessagePageWait)
            {
                Window.NextPage();
                PageTicks = 0;
            }
        }

        /// <summary>
        /// Draws the balloon's shape into its own picture, before the frame.
        /// </summary>
        public void Render(GraphicsDevice g, BrightSkyInterface Interface)
        {
            if (IsShown)
            {
                Bubble.Render(g, Interface.BalloonPaperSheet);
            }
        }

        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface)
        {
            if (!IsShown)
            {
                return;
            }

            Bubble.Draw(g);
            if (!Bubble.IsGrown)
            {
                return;
            }

            Window.DrawText(g, Interface, Bubble.TextX, Bubble.TextY, Bubble.TextColumns, Bubble.TextRows, GaijiFont.BalloonStyle);
            if (IsEndMarkShown && Interface.PageArrowSheet != null)
            {
                int MarkX = Bubble.TextX + (MessageBubble.CharWidth * Bubble.TextColumns >> 1) - EndMarkSize / 2;
                int MarkY = Bubble.TextY + MessageBubble.CharHeight * Bubble.TextRows;
                Interface.DrawSprite(g, Interface.PageArrowSheet, MarkX, MarkY, 0, 0, EndMarkSize, EndMarkSize);
            }
        }

        private void StepTimer(OpeningScript Script, bool IsPaused)
        {
            if (!IsPaused)
            {
                if (Script.MessageTimer > Script.CameraStep)
                {
                    Script.MessageTimer -= Script.CameraStep;
                }
                else
                {
                    Script.MessageNumber = OpeningScript.NoMessage;
                }
            }

            IsEndMarkShown = false;
            if (Script.KeyWait == OpeningScript.NoKeyWait)
            {
                return;
            }

            Script.MessageTimer = 2f * Script.CameraStep;
            if (Window.IsOpen && (Window.IsComplete || (!IsAutoPage && Window.IsWaiting)))
            {
                IsEndMarkShown = EndMarkTicks < EndMarkBlink / 2;
                EndMarkTicks = (EndMarkTicks + 1) % EndMarkBlink;
            }
        }

        private void Open(OpeningScript Script)
        {
            ShownNumber = Script.MessageNumber;
            Window.Open(new DungeonEventMessage(MonsterScript.ReadMessageCodes(ArrayMessageFile, 0, ShownNumber), string.Empty, ArrayCharacterName));
            Window.SetDrawSpeed(LettersPerTick);
            PageTicks = 0;
            IsEndMarkShown = false;
            int Columns;
            int Rows;
            Window.GetTextSize(out Columns, out Rows);
            Bubble.TextX = Script.MessagePosition.X;
            Bubble.TextY = ToScreenY(Script.MessagePosition.Y);
            Bubble.Open(Columns, Rows + 1);
        }

        /// <summary>
        /// The tail grows out of the balloon's middle toward the speaker, longer the farther aside they stand; a message with no tail place has
        /// none. The balloon then stays inside the frame (AbsFukidashiIn).
        /// </summary>
        private void Place(OpeningScript Script)
        {
            int TextX = Script.MessagePosition.X;
            int TextY = ToScreenY(Script.MessagePosition.Y);
            Bubble.GrowX = TextX;
            Bubble.GrowY = TextY;
            Bubble.IsTailOn = Script.MessageTail.X != 0;
            if (Bubble.IsTailOn)
            {
                Bubble.TailToX = Script.MessageTail.X;
                Bubble.TailToY = ToScreenY(Script.MessageTail.Y);
            }

            int Center = Bubble.WinX + (Bubble.WinWidth >> 1);
            int Offset = (Center - Bubble.TailToX) >> TailShareShift;
            Bubble.TailX = Center - Offset;
            Bubble.TailLength = TailBase + Math.Abs(Offset / TailLengthDivisor);
            if (Bubble.GrowY > Bubble.TailToY)
            {
                Bubble.TailY = Bubble.WinY + TailInset;
            }
            else
            {
                Bubble.TailY = Bubble.WinY + Bubble.WinHeight - TailInset;
            }

            int WinX = TextX - (int)(SideLetters * MessageBubble.CharWidth);
            int WinY = TextY - (int)(TopLines * MessageBubble.CharHeight);
            WinX = Math.Max(MarginLeft, Math.Min(WinX, MarginRight - Bubble.WinWidth));
            WinY = Math.Max(ToScreenY(MarginTop), Math.Min(WinY, ToScreenY(MarginBottom) - Bubble.WinHeight));
            Bubble.WinX = WinX;
            Bubble.WinY = WinY;
            Bubble.TextX = WinX + (int)(SideLetters * MessageBubble.CharWidth);
            Bubble.TextY = WinY + (int)(TopLines * MessageBubble.CharHeight);
        }
    }
}
