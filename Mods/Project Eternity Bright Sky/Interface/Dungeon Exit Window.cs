using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The window an event script opens at a floor's way out to ask where to go (_OPEN_ESCAPE_WINDOW, DngEscapeMsgInit, DngEscapeMsgLoop and
    /// DngEscapeMsgDraw of menu_misc.cpp): the town's picture (commenu/d0No.img, N the town's number) fills the screen, the choices (dunmsd00
    /// message 20, in the monster name's window: gold, table edge, its two rows centred on one) stand in a stay frame at 0xA0, 0x8C, and the
    /// explanation (message 12, in DngMes1's window) in another stay frame whose text ends 0x26 left of the screen's right edge, at 0x140 down.
    /// The screen fades in from black by 3 a frame. Up or Down switches between the rows, the first one first; Confirm fades the screen back
    /// to black by 3 a frame and then answers the row (1 for the next floor, 2 to leave for now); Cancel is only refused. The row under the
    /// hand keeps its colour and the other is drawn at twice its brightness (DrawGaijiFont's wide pass, cursor_lit off).
    /// </summary>
    public class DungeonExitWindow
    {
        public enum WindowStates { Closed, Choosing, FadingOut }

        /// <summary>
        /// The event item window's pad bits, which the screen gives both windows.
        /// </summary>
        public const int PadUp = EventItemWindow.PadUp;
        public const int PadDown = EventItemWindow.PadDown;
        public const int PadConfirm = EventItemWindow.PadConfirm;
        public const int PadCancel = EventItemWindow.PadCancel;

        public const int FirstAnswer = DungeonEventScript.NextFloorAnswer;
        public const int SecondAnswer = DungeonEventScript.LeaveAnswer;
        public const int OpaqueFade = 0x80;
        public const int FadeStep = 3;

        //dunmsd00_1.mes messages 20 and 12, the US texts.
        public const string ChoiceText = "To the next floor\nLeave Dungeon temporarily";
        public const string ExplanationText = "If you leave the Dungeon now\nyou can still reenter it at the\nnext level.";

        /// <summary>
        /// The choices' text corner for the US menus (title_x[1], 0x8C) and the rows its window centres them on (CharaNameMes.rows).
        /// </summary>
        public const int ChoiceTextX = 0xA0;
        public const int ChoiceTextY = 0x8C;
        public const int ChoiceCentreRows = 1;

        /// <summary>
        /// The explanation's text: its right edge 0x26 left of the screen's (0x280), its top at 0x140; three rows, as many as its lines.
        /// </summary>
        public const int ExplanationRight = 0x280 - 0x26;
        public const int ExplanationTextY = 0x140;

        private const int FrameTextX = 0x10;
        private const int FrameTextY = 0xE;
        private const int FrameExtraWidth = 0x20;
        private const int FrameExtraHeight = 0x1C;
        private const int FrameAlpha = 100;
        private const int HandShiftX = -0xC;
        private const int HandShiftY = -4;
        private const int HandU = 0x60;
        private const int HandV = 0x60;
        private const int HandSize = 0x20;

        private readonly BrightSkyInterface Interface;
        private readonly Texture2D[] ArrayTownSheet;

        public WindowStates State;
        public int Answer;
        public int Fade;

        private int Row;
        private int CursorY;
        private Texture2D TownSheet;

        /// <summary>
        /// ArrayTownSheet holds each dungeon's town picture by the dungeon's number, null where it is missing.
        /// </summary>
        public DungeonExitWindow(BrightSkyInterface Interface, Texture2D[] ArrayTownSheet)
        {
            this.Interface = Interface;
            this.ArrayTownSheet = ArrayTownSheet;
            State = WindowStates.Closed;
            Answer = 0;
            Fade = OpaqueFade;
            Row = 0;
            CursorY = 0;
            TownSheet = null;
        }

        public bool IsOpen
        {
            get
            {
                return State != WindowStates.Closed;
            }
        }

        /// <summary>
        /// The row the hand stands on, 0 for the next floor and 1 to leave.
        /// </summary>
        public int CursorRow
        {
            get
            {
                return Row;
            }
        }

        /// <summary>
        /// DngEscapeMsgInit: the dungeon's town picture, the hand on the first row, the screen black.
        /// </summary>
        public void Open(int DungeonNumber)
        {
            TownSheet = null;
            if (ArrayTownSheet != null && DungeonNumber >= 0 && DungeonNumber < ArrayTownSheet.Length)
            {
                TownSheet = ArrayTownSheet[DungeonNumber];
            }

            State = WindowStates.Choosing;
            Answer = 0;
            Fade = OpaqueFade;
            Row = 0;
            CursorY = 0;
        }

        /// <summary>
        /// One frame of DngEscapeMsgLoop with the pads pressed this frame (Pad bits), then of DngEscapeMsgDraw's fade. True once the screen is
        /// black again after a confirm: Answer then holds the row's answer and the window is closed.
        /// </summary>
        public bool Update(int Pad, DungeonSounds Sounds)
        {
            if (State == WindowStates.Closed)
            {
                return false;
            }

            if (State == WindowStates.Choosing)
            {
                if ((Pad & (PadUp | PadDown)) != 0)
                {
                    Row = 1 - Row;
                    Sounds.Play(DungeonSoundNumbers.MenuCursor);
                }

                if ((Pad & PadConfirm) != 0)
                {
                    State = WindowStates.FadingOut;
                    Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                }

                if ((Pad & PadCancel) != 0)
                {
                    Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }
            }
            else if (Fade >= OpaqueFade)
            {
                Answer = FirstAnswer + Row;
                State = WindowStates.Closed;
                return true;
            }

            CursorY = (CursorY + GaijiFont.NameStyle.CharHeight * Row) / 2;
            if (State == WindowStates.FadingOut)
            {
                Fade = Math.Min(OpaqueFade, Fade + FadeStep);
            }
            else
            {
                Fade = Math.Max(0, Fade - FadeStep);
            }

            return false;
        }

        /// <summary>
        /// The top of the choices' frame: centre_rows moves the text by half a row for each row past the window's one.
        /// </summary>
        public static int GetChoiceOffsetY()
        {
            return (GaijiFont.NameStyle.CharHeight * (ChoiceCentreRows - GetLines(ChoiceText).Length)) >> 1;
        }

        /// <summary>
        /// The explanation's text corner: NeedMesWinWH's widest line, put left of ExplanationRight.
        /// </summary>
        public int GetExplanationTextX()
        {
            return ExplanationRight - Interface.Font.MeasureWidth(ExplanationText, GaijiFont.MessageStyle);
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (!IsOpen)
            {
                return;
            }

            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, Color.Black);
            if (TownSheet != null)
            {
                Interface.DrawStretchedSprite(g, TownSheet, new Rectangle(0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight), 0, 0, TownSheet.Width,
                    TownSheet.Height, Color.White);
            }

            int OffsetY = GetChoiceOffsetY();
            DrawFrame(g, ChoiceText, GaijiFont.NameStyle, ChoiceTextX, ChoiceTextY + OffsetY);
            string[] ArrayLine = GetLines(ChoiceText);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.DrawText(g, ArrayLine[L], ChoiceTextX, ChoiceTextY + OffsetY + L * GaijiFont.NameStyle.CharHeight, GaijiFont.NameStyle,
                    GaijiFont.NameStyle.DefaultColor, BrightSkyInterface.FullIntensity, L != Row);
            }

            int ExplanationTextX = GetExplanationTextX();
            DrawFrame(g, ExplanationText, GaijiFont.MessageStyle, ExplanationTextX, ExplanationTextY);
            Interface.DrawText(g, ExplanationText, ExplanationTextX, ExplanationTextY, GaijiFont.MessageStyle, BrightSkyInterface.FullIntensity);

            Interface.DrawSprite(g, Interface.GaijiSheet, ChoiceTextX + HandShiftX, ChoiceTextY + OffsetY + CursorY + HandShiftY, HandU, HandV, HandSize, HandSize);

            if (Fade > 0)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, Fade));
            }
        }

        /// <summary>
        /// The stay frame around a text (DrawMesWin): as wide as its longest line's letters plus 0x20, as high as its rows plus 0x1C, 0x10 left
        /// of and 0xE above the text.
        /// </summary>
        private void DrawFrame(CustomSpriteBatch g, string Text, GaijiTextStyle Style, int TextX, int TextY)
        {
            string[] ArrayLine = GetLines(Text);
            int Columns = 0;
            foreach (string ActiveLine in ArrayLine)
            {
                Columns = Math.Max(Columns, ActiveLine.Length);
            }

            int Width = Style.CharWidth * Columns + FrameExtraWidth;
            int Height = Style.CharHeight * ArrayLine.Length + FrameExtraHeight;
            Interface.DrawWindow(g, TextX - FrameTextX, TextY - FrameTextY, Width, Height, FrameAlpha);
        }

        private static string[] GetLines(string Text)
        {
            return Text.Split('\n');
        }
    }
}
