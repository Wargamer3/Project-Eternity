using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The floor's title as a floor starts (FloorTitleOn, then MainDraw's English layout from TEX_Floor1, the dungeon's floor0N sheet):
    /// the dungeon's name and the floor's number fade in by 4 a tick to 0x80, stay 120 ticks and fade out by 4, with LIMITED ZONE under
    /// them while the floor is a zone, or the back floor's label on a back floor (BtUraDongeon). The sheet's first row holds the name, the
    /// second the digits, the third LIMITED ZONE and the back floor's label.
    /// </summary>
    public class DungeonFloorTitle
    {
        public enum TitleSteps { FadeIn, Hold, FadeOut, Off }

        public const int AlphaStep = 4;
        public const int HoldTicks = 0x78;
        private const int TitleY = 0xAA;
        private const int TitleHeight = 0x32;
        private const int DigitWidth = 0x26;
        private const int DigitV = 0x32;
        private const int OnesX = 0x15A;
        private const int TensX = 0x136;
        private const int HundredsX = 0x112;
        private const int TensNameShift = -0x24;
        private const int ZoneX = 0xD4;
        private const int ZoneY = 0xE6;
        private const int ZoneU = 0;
        private const int ZoneV = 0x78;
        private const int ZoneWidth = 0xF0;
        private const int ZoneHeight = 0x30;
        private const int BackFloorX = 0x110;
        private const int BackFloorY = 0xE6;
        private const int BackFloorU = 0x110;
        private const int BackFloorV = 0x78;
        private const int BackFloorWidth = 0x60;
        private const int BackFloorHeight = 0x38;

        public TitleSteps Step;
        public int Alpha;
        public int HoldTicksLeft;

        /// <summary>
        /// _SET_FLOOR_TITLE_OFF (floor_title_off): the title keeps its time but is not drawn, until the next floor starts it.
        /// </summary>
        public bool IsHidden;

        public DungeonFloorTitle()
        {
            Step = TitleSteps.Off;
            Alpha = 0;
            HoldTicksLeft = 0;
            IsHidden = false;
        }

        public bool IsShown
        {
            get
            {
                return Step != TitleSteps.Off;
            }
        }

        /// <summary>
        /// FloorTitleOn, when a floor starts (go dungeon): the title starts clear.
        /// </summary>
        public void Start()
        {
            Restart();
            IsHidden = false;
        }

        /// <summary>
        /// _GO_DUNGEON at the end of a floor's start: the title starts over, but stays undrawn when the script turned it off.
        /// </summary>
        public void Restart()
        {
            Step = TitleSteps.FadeIn;
            Alpha = 0;
            HoldTicksLeft = 0;
        }

        /// <summary>
        /// The play loop's startCnt2 steps: the tick that finds the title fully shown starts the hold, the tick that finds the hold over
        /// starts the fade out, and the tick after the title is clear again ends it.
        /// </summary>
        public void Update()
        {
            switch (Step)
            {
                case TitleSteps.FadeIn:
                    if (Alpha < BrightSkyInterface.FullIntensity)
                    {
                        Alpha += AlphaStep;
                    }
                    else
                    {
                        HoldTicksLeft = HoldTicks;
                        Step = TitleSteps.Hold;
                    }
                    break;

                case TitleSteps.Hold:
                    if (HoldTicksLeft > 0)
                    {
                        --HoldTicksLeft;
                    }
                    else
                    {
                        Step = TitleSteps.FadeOut;
                    }
                    break;

                case TitleSteps.FadeOut:
                    if (Alpha > 0)
                    {
                        Alpha -= AlphaStep;
                    }
                    else
                    {
                        Step = TitleSteps.Off;
                    }
                    break;
            }
        }

        /// <summary>
        /// The name's pieces, the floor's number in up to three digits ending at 0x15A plus DigitShift, and the back floor's label when
        /// IsBackFloor, else LIMITED ZONE when IsLimitZone.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D Sheet, List<DungeonTitlePiece> ListPiece, int DigitShift, int FloorNumber,
            bool IsLimitZone, bool IsBackFloor)
        {
            if (!IsShown || IsHidden || Sheet == null)
            {
                return;
            }

            Color TitleColor = BrightSkyInterface.GetAlpha(Alpha);
            foreach (DungeonTitlePiece ActivePiece in ListPiece)
            {
                int X = ActivePiece.X;
                if (ActivePiece.MovesWithTens && FloorNumber >= 10)
                {
                    X += TensNameShift;
                }

                Interface.DrawSprite(g, Sheet, X, TitleY, ActivePiece.U, 0, ActivePiece.Width, TitleHeight, TitleColor);
            }

            if (IsBackFloor)
            {
                Interface.DrawSprite(g, Sheet, BackFloorX, BackFloorY, BackFloorU, BackFloorV, BackFloorWidth, BackFloorHeight, TitleColor);
            }
            else if (IsLimitZone)
            {
                Interface.DrawSprite(g, Sheet, ZoneX, ZoneY, ZoneU, ZoneV, ZoneWidth, ZoneHeight, TitleColor);
            }

            int Number = FloorNumber;
            if (Number >= 100)
            {
                DrawDigit(g, Interface, Sheet, DigitShift + HundredsX, Number / 100, TitleColor);
                Number %= 100;
                DrawDigit(g, Interface, Sheet, DigitShift + TensX, Number / 10, TitleColor);
            }
            else if (Number >= 10)
            {
                DrawDigit(g, Interface, Sheet, DigitShift + TensX, Number / 10, TitleColor);
            }

            DrawDigit(g, Interface, Sheet, DigitShift + OnesX, Number % 10, TitleColor);
        }

        private static void DrawDigit(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D Sheet, int X, int Digit, Color TitleColor)
        {
            Interface.DrawSprite(g, Sheet, X, TitleY, Digit * DigitWidth, DigitV, DigitWidth, TitleHeight, TitleColor);
        }
    }
}
