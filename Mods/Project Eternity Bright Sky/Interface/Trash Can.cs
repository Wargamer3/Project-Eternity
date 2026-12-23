using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The trash beside the player's board (CommonTrushDraw): lit while the hand is on it, its lid flapping when something is thrown in.
    /// </summary>
    public class TrashCan
    {
        private const int X = 0x232;
        private const int SourceY = 0x90;
        private const int Size = 0x30;

        /// <summary>
        /// The pictures' places on the board's sheet, side by side.
        /// </summary>
        private const int PointedAtU = 0x130;
        private const int LiftedLidU = 0x160;
        private const int ClosedU = 0x190;
        private const int OtherLidU = 0x1C0;

        /// <summary>
        /// The throw shows the lifted lid up to its frame 3 and from its frame 13, the other one from 7 to 9 and the closed can between them.
        /// </summary>
        private const int FirstLiftedEnd = 3;
        private const int OtherLidStart = 7;
        private const int OtherLidEnd = 9;
        private const int SecondLiftedStart = 13;
        private const int LastFrame = 16;

        private readonly BrightSkyInterface Interface;

        private bool IsThrowing;
        private int Frame;

        public TrashCan(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            IsThrowing = false;
            Frame = 0;
        }

        /// <summary>
        /// Where the picture starts on the sheet.
        /// </summary>
        public static int GetSourceX(bool IsPointedAt, bool IsThrowing, int Frame)
        {
            if (IsThrowing)
            {
                if (Frame <= FirstLiftedEnd || Frame >= SecondLiftedStart)
                {
                    return LiftedLidU;
                }

                if (Frame >= OtherLidStart && Frame <= OtherLidEnd)
                {
                    return OtherLidU;
                }

                return ClosedU;
            }

            if (IsPointedAt)
            {
                return PointedAtU;
            }

            return ClosedU;
        }

        public void Throw()
        {
            IsThrowing = true;
            Frame = 0;
        }

        public void Rest()
        {
            IsThrowing = false;
            Frame = 0;
        }

        public void Step()
        {
            if (!IsThrowing)
            {
                return;
            }

            ++Frame;
            if (Frame > LastFrame)
            {
                Rest();
            }
        }

        public void Draw(CustomSpriteBatch g, int Y, bool IsPointedAt, int Alpha)
        {
            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(X, Y + 1, Size, Size - 1), GetSourceX(IsPointedAt, IsThrowing, Frame), SourceY,
                Size, Size, BrightSkyInterface.GetAlpha(Alpha));
        }
    }
}
