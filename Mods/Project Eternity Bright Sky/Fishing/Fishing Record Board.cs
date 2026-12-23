using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The largest twenty catches (_GOTO_FISH_RANKING, FishRecordViewBoard): each row its medal and place, the fish and its size.
    /// </summary>
    public class FishingRecordBoard : FishingBoard
    {
        public const int ShownRanks = 20;
        private const int LastPageTop = 0x10;
        private const int TopAfterLastPage = 0xF;
        private const int TitleWidth = 0x10C;
        private const int HeadU = 0x160;
        private const int HeadV = 0x1A;
        private const int HeadWidth = 0x44;
        private const int LastHeadWidth = 0x74;
        private const int HeadHeight = 0x1C;
        private const int HeadCount = 3;
        private const float BarStep = 6.3f;
        private const float BarLength = 23.5f;
        private const int BarTop = 0x2A;
        private const int BarU = 0x110;
        private const int BarV = 0xD0;
        private const int DigitU = 0x158;
        private const int DigitV = 0xDC;
        private const int DigitWidth = 0xE;
        private const int DigitHeight = 0x12;
        private const int MedalU = 0x160;
        private const int MedalSize = 0x20;
        private const int MedalHeight = 0x1B;
        private const int SizeRight = 0xFE;
        private const int NameLeft = 0x3E;
        private const int GarayanU = 0x1D8;
        private const int GarayanV = 0xB4;
        private const int GarayanSize = 0x28;

        private static readonly int[] ArrayHeadStep = { 0x54, 0x5A, 0 };

        private readonly Texture2D Sheet;
        private readonly byte[] ArrayMessage;
        private FishingRecords Records;

        public FishingRecordBoard(BrightSkyInterface Interface, Texture2D Sheet, byte[] ArrayMessage)
            : base(Interface)
        {
            this.Sheet = Sheet;
            this.ArrayMessage = ArrayMessage;
            Records = null;
        }

        public void Open(FishingRecords NewRecords)
        {
            Records = NewRecords;
            OpenBoard();
        }

        protected override void UpdateBoard(int PadBits)
        {
            MoveCursor(PadBits, ShownRanks - 1, LastPageTop, TopAfterLastPage);
            if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                FadeOut();
            }
        }

        protected override void DrawBoard(CustomSpriteBatch g, int Alpha)
        {
            if (Sheet == null)
            {
                return;
            }

            Color SheetColor = BrightSkyInterface.GetAlpha(Alpha);
            DrawTitle(g, Sheet, TitleWidth, SheetColor);
            Interface.DrawSprite(g, Sheet, BoardX, BoardY, 0, 0, BoardWidth, BoardHeight, SheetColor);
            int HeadX = BoardX + 0x10;
            for (int H = 0; H < HeadCount; ++H)
            {
                int Width = HeadWidth;
                if (H == HeadCount - 1)
                {
                    Width = LastHeadWidth;
                }

                Interface.DrawSprite(g, Sheet, HeadX, BoardY - 0xE, HeadU, HeadV + H * HeadHeight, Width, HeadHeight - 1, SheetColor);
                HeadX += ArrayHeadStep[H];
            }

            DrawScrollBar(g, Sheet, (int)(BoardY + BarTop + BarStep * Top), BarLength, BarU, BarV, Alpha);
            for (int R = 0; R < VisibleRows; ++R)
            {
                DrawRank(g, Top + R, BoardX + 0x12, BoardY + 6 + R * RowHeight, SheetColor, Alpha);
            }

            if (Records.GarayanCount > 0)
            {
                Interface.DrawSprite(g, Sheet, BoardX + 0x134, BoardY + 0xB6, GarayanU, GarayanV, GarayanSize, GarayanSize, SheetColor);
            }

            DrawHand(g);
        }

        private void DrawRank(CustomSpriteBatch g, int Place, int X, int Y, Color SheetColor, int Alpha)
        {
            bool IsChosen = Place == Cursor;
            int ActiveDigitV = DigitV;
            if (IsChosen)
            {
                ActiveDigitV += DigitHeight;
            }

            // The first place has its own medal; the others share one, lit under the hand.
            int ActiveMedalU = MedalU;
            if (Place != 0)
            {
                ActiveMedalU += MedalSize;
                if (IsChosen)
                {
                    ActiveMedalU += MedalSize;
                }
            }

            int MedalX = X + 0x10;
            Interface.DrawSprite(g, Sheet, MedalX, Y + 0x14, ActiveMedalU, 0, MedalSize, MedalHeight - 1, SheetColor);
            int NumberX = MedalX + 0x14;
            if (Place + 1 >= 10)
            {
                NumberX += DigitWidth / 2;
            }

            DrawDigits(g, Place + 1, NumberX, Y + 0x18, ActiveDigitV, SheetColor);
            FishingRank ActiveRank = Records.GetRank(Place);
            if (ActiveRank == null || ActiveRank.Size <= 0)
            {
                return;
            }

            DrawDigits(g, ActiveRank.Size, X + SizeRight, Y + 0x18, ActiveDigitV, SheetColor);
            Interface.DrawSprite(g, Sheet, X + SizeRight, Y + 0x16, DigitU + DigitWidth * 10, ActiveDigitV, DigitWidth * 2, DigitHeight, SheetColor);
            Interface.DrawText(g, FishingMessages.GetLine(ArrayMessage, FishKind.GetNameMessage(ActiveRank.Kind)), X + NameLeft, Y + 0x14, GaijiFont.MenuNameStyle, Alpha);
        }

        /// <summary>
        /// DrawMenuNumber: the digits end at RightX.
        /// </summary>
        private void DrawDigits(CustomSpriteBatch g, int Value, int RightX, int Y, int V, Color SheetColor)
        {
            string Digits = Value.ToString(CultureInfo.InvariantCulture);
            for (int D = 0; D < Digits.Length; ++D)
            {
                Interface.DrawSprite(g, Sheet, RightX - (Digits.Length - D) * DigitWidth, Y, DigitU + (Digits[D] - '0') * DigitWidth, V, DigitWidth, DigitHeight,
                    SheetColor);
            }
        }
    }
}
