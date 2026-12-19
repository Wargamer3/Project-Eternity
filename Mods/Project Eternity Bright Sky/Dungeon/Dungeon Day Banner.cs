using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The town's day banner (EdStartDrawDay, DrawDay): "Day N" and the new period's word from the whatsday picture of esys (the English
    /// cells), centred at the screen's middle, 228 lines down. Its count starts at 5 and loses 0.02 a frame: it fades in while above 4,
    /// holds to 1, then fades out. The period shown is the one after EdGetTime's (day, evening, night, morning order wrapped).
    /// </summary>
    public class DungeonDayBanner
    {
        public const string PictureName = "whatsday";
        private const float StartCount = 5f;
        private const float CountStep = 0.02f;
        private const float FadeInEnd = 4f;
        private const float FadeOutStart = 1f;
        private const int FullAlpha = 128;
        private const int CenterX = 0x140;
        private const int WordY = 0xE4;
        private const int DigitY = 0xE2;
        private const int DigitWidth = 0x18;
        private const int DigitHeight = 0x20;
        private const int DigitsPerRow = 5;
        private const int DigitStep = 32;
        private const int EnglishGap = 0x48;
        private const int PartGap = 0xC;
        private const float FrameHeight = 448f;
        private const int PeriodCount = 4;
        private static readonly Rectangle WordCell = new Rectangle(0x78, 0x62, 0x65, 0x20);
        private static readonly Rectangle WordEndCell = new Rectangle(0xDD, 0x62, 0x22, 0x20);
        private static readonly Rectangle NichiCell = new Rectangle(0x64, 0x40, 0x10, 0x18);
        private static readonly Rectangle[] ArrayPeriodCell =
        {
            new Rectangle(0x78, 2, 0x50, 0x20),
            new Rectangle(0x78, 0x22, 0x68, 0x20),
            new Rectangle(0x78, 0x42, 0x38, 0x20),
            new Rectangle(0xC8, 0x42, 0x38, 0x20),
        };

        public float Count;
        public bool IsShown;

        public DungeonDayBanner()
        {
            Clear();
        }

        /// <summary>
        /// EdStartDrawDay.
        /// </summary>
        public void Start()
        {
            Count = StartCount;
            IsShown = true;
        }

        /// <summary>
        /// EdInitDrawDay.
        /// </summary>
        public void Clear()
        {
            Count = 0f;
            IsShown = false;
        }

        /// <summary>
        /// One frame of DrawDay's count.
        /// </summary>
        public void Step()
        {
            if (!IsShown)
            {
                return;
            }

            Count -= CountStep;
            if (Count < 0f)
            {
                Clear();
            }
        }

        public int GetAlpha()
        {
            if (Count > FadeInEnd)
            {
                return (int)(FullAlpha * (StartCount - Count));
            }

            if (Count > FadeOutStart)
            {
                return FullAlpha;
            }

            return (int)(FullAlpha * Count);
        }

        /// <summary>
        /// The banner for day Day (counted from 0) at period Period (EdGetTime: day 0, evening 1, night 2, morning 3).
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D Picture, int Day, int Period)
        {
            if (!IsShown || Picture == null)
            {
                return;
            }

            int ShownDay = Day + 1;
            int Week = Period + 1;
            if (Week >= PeriodCount)
            {
                Week = 0;
            }

            int DigitCount = 1;
            if (ShownDay >= 10)
            {
                ++DigitCount;
            }

            if (ShownDay >= 100)
            {
                ++DigitCount;
            }

            if (ShownDay >= 1000)
            {
                ++DigitCount;
            }

            Rectangle WeekCell = ArrayPeriodCell[Week];
            Color SpriteColor = BrightSkyInterface.GetColor(FullAlpha, FullAlpha, FullAlpha, GetAlpha());
            int Width = WeekCell.Width + WordEndCell.Width + WordCell.Width + (DigitCount - 1) * DigitStep + EnglishGap;
            int X = CenterX - (Width >> 1);
            DrawCell(g, Interface, Picture, X, WordY, WordCell, SpriteColor);
            X += WordCell.Width + PartGap;
            DrawCell(g, Interface, Picture, X, WordY, WordEndCell, SpriteColor);
            X += WordEndCell.Width + PartGap;
            int[] ArrayDigit = new int[] { ShownDay % 10, ShownDay % 100 / 10, ShownDay % 1000 / 100, ShownDay / 1000 };
            for (int N = DigitCount; N > 0; --N)
            {
                int Value = ArrayDigit[N - 1];
                Rectangle Digit = new Rectangle(DigitWidth * (Value % DigitsPerRow), DigitHeight * (Value / DigitsPerRow), DigitWidth, DigitHeight);
                DrawCell(g, Interface, Picture, X, DigitY, Digit, SpriteColor);
                X += DigitWidth;
            }

            DrawCell(g, Interface, Picture, X, WordY, NichiCell, SpriteColor);
            X += NichiCell.Width;
            DrawCell(g, Interface, Picture, X, WordY, WeekCell, SpriteColor);
        }

        private static void DrawCell(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D Picture, int X, int Y, Rectangle Cell, Color SpriteColor)
        {
            float LineScale = BrightSkyInterface.ScreenHeight / FrameHeight;
            Rectangle ScreenRectangle = new Rectangle(X, (int)(Y * LineScale), Cell.Width, (int)(Cell.Height * LineScale));
            Interface.DrawStretchedSprite(g, Picture, ScreenRectangle, Cell.X, Cell.Y, Cell.Width, Cell.Height, SpriteColor);
        }
    }
}
