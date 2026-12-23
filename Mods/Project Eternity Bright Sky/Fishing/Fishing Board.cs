using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the exchange's board and the records' share: they fade in and out over 32 ticks while the town behind dims to half, show five rows of
    /// a list, turned a page by the sides and the shoulder buttons, and point a hand at the row chosen.
    /// </summary>
    public abstract class FishingBoard
    {
        public enum BoardStates { Closed, FadeIn, FadeOut, Choosing, Confirm, Refused }

        public const int VisibleRows = 5;
        public const int RowHeight = 0x22;
        public const int BoardX = 0x9C;
        public const int BoardY = 0x6A;
        protected const int BoardWidth = 0x160;
        protected const int BoardHeight = 0xD0;
        private const int TitleX = 0x50;
        private const int TitleY = 0x32;
        private const int TitleHeight = 0x28;
        protected const int RowLeft = 0x16;
        protected const int RowTop = 0x14;
        protected const int BarX = 0x144;
        protected const int NoSound = -1;
        private const int HandShift = 0x1C;
        private const int HandSnap = 2;
        private const float HandEase = 4f;
        private const int StartHandY = 0x7E;
        private const int FadeTicks = 0x20;
        private const int FadeAlphaStep = 4;
        private const int FadeDimStep = 2;
        private const int DimBrightness = 0x40;
        private const int BarCapHeight = 4;

        protected readonly BrightSkyInterface Interface;
        public BoardStates State;
        public int Cursor;
        public int Top;
        protected int FadeCount;
        protected int HandX;
        protected int HandY;
        protected int VibeTicks;
        private int Sound;

        protected FishingBoard(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            State = BoardStates.Closed;
            Sound = NoSound;
        }

        public bool IsOpen
        {
            get
            {
                return State != BoardStates.Closed;
            }
        }

        /// <summary>
        /// The sound asked for since the last call, or a negative number.
        /// </summary>
        public int TakeSound()
        {
            int TakenSound = Sound;
            Sound = NoSound;
            return TakenSound;
        }

        /// <summary>
        /// A tick with the buttons of ShopBoardMenu just pressed; true once the board has faded out.
        /// </summary>
        public bool Update(int PadBits)
        {
            ++VibeTicks;
            switch (State)
            {
                case BoardStates.FadeIn:
                    ++FadeCount;
                    if (FadeCount > FadeTicks)
                    {
                        State = BoardStates.Choosing;
                        FadeCount = 0;
                    }
                    break;

                case BoardStates.FadeOut:
                    ++FadeCount;
                    if (FadeCount > FadeTicks)
                    {
                        State = BoardStates.Closed;
                        return true;
                    }
                    break;

                case BoardStates.Choosing:
                case BoardStates.Confirm:
                case BoardStates.Refused:
                    UpdateBoard(PadBits);
                    break;
            }

            StepHand();
            return false;
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (!IsOpen)
            {
                return;
            }

            int Brightness = DimBrightness;
            int Alpha = BrightSkyInterface.FullIntensity;
            if (State == BoardStates.FadeIn)
            {
                Brightness = Math.Max(BrightSkyInterface.FullIntensity - FadeCount * FadeDimStep, DimBrightness);
                Alpha = Math.Min(FadeCount * FadeAlphaStep, BrightSkyInterface.FullIntensity);
            }
            else if (State == BoardStates.FadeOut)
            {
                Brightness = Math.Min(DimBrightness + FadeCount * FadeDimStep, BrightSkyInterface.FullIntensity);
                Alpha = Math.Max(BrightSkyInterface.FullIntensity - FadeCount * FadeAlphaStep, 0);
            }

            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight,
                BrightSkyInterface.GetColor(0, 0, 0, BrightSkyInterface.FullIntensity - Brightness));
            DrawBoard(g, Alpha);
        }

        protected abstract void UpdateBoard(int PadBits);

        /// <summary>
        /// FishImageIconDraw: the board's icon and title, under the board on its sheet.
        /// </summary>
        protected void DrawTitle(CustomSpriteBatch g, Texture2D Sheet, int TitleWidth, Color SheetColor)
        {
            Interface.DrawSprite(g, Sheet, TitleX, TitleY, 0, BoardHeight, TitleWidth, TitleHeight, SheetColor);
        }

        protected abstract void DrawBoard(CustomSpriteBatch g, int Alpha);

        protected void OpenBoard()
        {
            State = BoardStates.FadeIn;
            FadeCount = 0;
            Cursor = 0;
            Top = 0;
            HandY = StartHandY;
            HandX = BoardX + RowLeft - HandShift;
            VibeTicks = 0;
        }

        protected void PlaySound(int NewSound)
        {
            Sound = NewSound;
        }

        /// <summary>
        /// The sides and the shoulder buttons turn five rows, up and down move the hand, the list following it. LastRow is the last row the hand
        /// reaches, TopLimit the last top a page may give and TopAfterLimit the top past it.
        /// </summary>
        protected void MoveCursor(int PadBits, int LastRow, int TopLimit, int TopAfterLimit)
        {
            int OldCursor = Cursor;
            if ((PadBits & (ShopBoardMenu.PadR1 | ShopBoardMenu.PadRight)) != 0)
            {
                Top += VisibleRows;
                Cursor += VisibleRows;
            }

            if ((PadBits & (ShopBoardMenu.PadL1 | ShopBoardMenu.PadLeft)) != 0)
            {
                Top -= VisibleRows;
                Cursor -= VisibleRows;
                if (Cursor < 0 || Top < 0)
                {
                    Cursor = 0;
                    Top = 0;
                }
            }

            if ((PadBits & ShopBoardMenu.PadUp) != 0)
            {
                Cursor = Math.Max(Cursor - 1, 0);
                Top = Math.Min(Top, Cursor);
            }

            if ((PadBits & ShopBoardMenu.PadDown) != 0)
            {
                Cursor = Math.Min(Cursor + 1, LastRow);
                Top = Math.Max(Top, Cursor - (VisibleRows - 1));
            }

            Cursor = Math.Min(Cursor, LastRow);
            if (Top > TopLimit)
            {
                Top = TopAfterLimit;
            }

            if (Cursor != OldCursor)
            {
                PlaySound(DungeonSoundNumbers.MenuCursor);
            }
        }

        protected void FadeOut()
        {
            State = BoardStates.FadeOut;
            FadeCount = 0;
        }

        protected void DrawHand(CustomSpriteBatch g)
        {
            Interface.DrawHand(g, HandX, HandY, VibeTicks, BrightSkyInterface.PointingHandU);
        }

        /// <summary>
        /// The scroll bar's two caps and the length between them.
        /// </summary>
        protected void DrawScrollBar(CustomSpriteBatch g, Texture2D Sheet, int Y, float Length, int U, int V, int Alpha)
        {
            Color BarColor = BrightSkyInterface.GetAlpha(Alpha);
            int X = BoardX + BarX;
            Interface.DrawSprite(g, Sheet, X, Y, U, V, BarCapHeight * 2, BarCapHeight, BarColor);
            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X, Y + BarCapHeight, BarCapHeight * 2, (int)Length), U, V + BarCapHeight, BarCapHeight * 2,
                BarCapHeight, BarColor);
            Interface.DrawSprite(g, Sheet, X, (int)(Y + BarCapHeight + Length), U, V + BarCapHeight * 2, BarCapHeight * 2, BarCapHeight, BarColor);
        }

        /// <summary>
        /// Where the hand goes: beside its row, unless the board points it elsewhere.
        /// </summary>
        protected virtual void GetHandTarget(out int X, out int Y)
        {
            X = BoardX + RowLeft - HandShift;
            Y = BoardY + RowTop + (Cursor - Top) * RowHeight;
        }

        private void StepHand()
        {
            int TargetX;
            int TargetY;
            GetHandTarget(out TargetX, out TargetY);
            HandX = TargetX;
            HandY += (int)((TargetY - HandY) / HandEase);
            if (Math.Abs(HandY - TargetY) < HandSnap)
            {
                HandY = TargetY;
            }
        }
    }
}
