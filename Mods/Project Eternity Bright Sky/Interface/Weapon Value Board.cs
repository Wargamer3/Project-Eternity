using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The three boards of a weapon's values (DrawWeaponTagBoard): WHP, ABS and stats, the elements, then the anti-monster values, each with
    /// its gauge. Before a build up a value still under the target's is written in red. Without a target the values count what is set in the weapon;
    /// the elements' board also shows alone, to choose one.
    /// </summary>
    public class WeaponValueBoard
    {
        public const int PageCount = 3;
        public const int StatusPage = 0;
        public const int ElementPage = 1;

        private const int BoardWidth = 0xD4;
        private const int BoardHeight = 0xAA;
        private const int HiddenCardBrightness = 0x40;
        private const int GaugeHeight = 8;
        private const int GaugeBlockWidth = 4;
        private const int LongGaugeWidth = 0x80;
        private const int ShortGaugeWidth = 0x40;
        private const int DigitU = 0xD4;
        private const int DigitV = 500;
        private const int DigitWidth = 12;
        private const int DigitHeight = 13;
        private const int SlashU = DigitU + 0x78;
        private const int WHPDigitStep = 0x1E;
        private const int WHPSlashOffset = 0x20;
        private const int AbsSlashOffset = 0xB;
        private const int AbsOverlap = 2;
        private const int StatusColumnX = 0x4B;
        private const int TopGaugeWidth = 0x7E;
        private const int StatCount = 4;
        private const int MonsterRowCount = 5;
        private const int StatColor = 0;
        private const int ElementColor = 4;
        private const int MonsterColor = 9;

        private readonly BrightSkyInterface Interface;

        /// <summary>
        /// MenuColorInfo2's gauge colours from the attack's on (its entries 3 to 21): top left, top right, bottom left and bottom right of
        /// attack, endurance, speed, magic, the five elements and the ten monster families.
        /// </summary>
        private readonly int[] ArrayGaugeColor;

        public WeaponValueBoard(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            ArrayGaugeColor = new int[]
            {
                0x1DF7A1, 0x61BA9D, 0x0A7B0A, 0x10442F,
                0xFEC400, 0x99A963, 0x556200, 0x223C16,
                0x21BFFD, 0x40BAB4, 0x0B5F6E, 0x054438,
                0xDD96FD, 0x9195B1, 0x464B6E, 0x1F3237,
                0xED0000, 0x986F64, 0x650000, 0x372C24,
                0x1F2EF1, 0x5494C9, 0x0D1B7D, 0x1A4258,
                0xEEBE00, 0xB3D762, 0x656E00, 0x426923,
                0x0F9500, 0x4DD765, 0x065700, 0x176924,
                0xEE15F1, 0xAB91B9, 0x650C7D, 0x3E4050,
                0x38C30B, 0x59C46D, 0x156600, 0x1B552A,
                0x7756E5, 0x6F94A1, 0x2C2B6E, 0x223D3E,
                0x52C2ED, 0x62C3A7, 0x1F6671, 0x1E5540,
                0xB07D0C, 0x82976A, 0x414102, 0x293E24,
                0x8CEE08, 0x76A869, 0x348500, 0x254724,
                0xCC8007, 0x8CA263, 0x4C4200, 0x2D4321,
                0x24D4F3, 0x529CB3, 0x0D7673, 0x184045,
                0xC0BCBC, 0x87C3A1, 0x476259, 0x2B551A,
                0xCCB104, 0x8CC354, 0x4C5C00, 0x2C551A,
                0xD438CC, 0x8E86A2, 0x4F1A61, 0x2D363E,
            };
        }

        /// <summary>
        /// The boards overlap like cards: the shown page's is drawn last, over the tabs of the two others.
        /// </summary>
        public void Draw(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, Weapon Target, int Page)
        {
            DrawCards(g, X, Y, Page, BrightSkyInterface.FullIntensity);

            switch (Page)
            {
                case StatusPage:
                    DrawStatus(g, X, Y, ShownWeapon, Target);
                    break;

                case ElementPage:
                    DrawElements(g, X, Y, ShownWeapon, Target);
                    break;

                default:
                    DrawFamilies(g, X, Y, ShownWeapon, Target);
                    break;
            }
        }

        /// <summary>
        /// WEP_MENU_ELEMENT's board: the elements with what is set in the weapon counted, the two other cards dark behind it.
        /// </summary>
        public void DrawElementChoice(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon)
        {
            DrawCards(g, X, Y, ElementPage, HiddenCardBrightness);
            DrawElements(g, X, Y, ShownWeapon, null);
        }

        private void DrawCards(CustomSpriteBatch g, int X, int Y, int Page, int HiddenBrightness)
        {
            for (int P = 0; P < Page; ++P)
            {
                DrawCard(g, X, Y, P, HiddenBrightness);
            }

            for (int P = PageCount - 1; P > Page; --P)
            {
                DrawCard(g, X, Y, P, HiddenBrightness);
            }

            DrawCard(g, X, Y, Page, BrightSkyInterface.FullIntensity);
        }

        private void DrawCard(CustomSpriteBatch g, int X, int Y, int Page, int Brightness)
        {
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, X, Y, 0, Page * BoardHeight, BoardWidth, BoardHeight,
                BrightSkyInterface.GetColor(Brightness, Brightness, Brightness, BrightSkyInterface.FullIntensity));
        }

        /// <summary>
        /// DrawWeaponStatusTag: the WHP and ABS with their maximums, then attack, endurance, speed and magic.
        /// </summary>
        private void DrawStatus(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, Weapon Target)
        {
            int GaugeX = X + StatusColumnX;
            int WHP = (int)Math.Ceiling(ShownWeapon.WHP);
            int FullWidth = ShownWeapon.MaximumWHP * TopGaugeWidth / OwnedWeapon.MaximumStat;
            int WHPWidth = Math.Max(0, WHP) * FullWidth / Math.Max(1, ShownWeapon.MaximumWHP);
            Interface.FillBox(g, GaugeX, Y + 0x30, FullWidth, GaugeHeight, BrightSkyInterface.GetPlainColor(0x4F, 0x4F, 0x4F, BrightSkyInterface.FullIntensity));
            Interface.DrawGradient(g, GaugeX, Y + 0x30, Math.Min(WHPWidth, TopGaugeWidth), GaugeHeight,
                BrightSkyInterface.GetPlainColor(0xFF, 0x80, 0x00, BrightSkyInterface.FullIntensity), BrightSkyInterface.GetPlainColor(0xFF, 0x20, 0x00, BrightSkyInterface.FullIntensity));
            DrawWHPNumbers(g, GaugeX, Y + 0x28, WHP, ShownWeapon.MaximumWHP);

            int Abs = (int)ShownWeapon.Abs;
            int AbsWidth = Math.Min(Abs * LongGaugeWidth / ShownWeapon.AbsForNextLevel, TopGaugeWidth);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(GaugeX, Y + 0x48, AbsWidth, GaugeHeight), 0x100, 0x78, 8, 8, Color.White);
            DrawAbsNumbers(g, GaugeX, Y + 0x40, Abs, ShownWeapon.AbsForNextLevel);

            int[] ArrayValue = new int[] { ShownWeapon.Attack, ShownWeapon.Endurance, ShownWeapon.Speed, ShownWeapon.Magic };
            int[] ArrayTarget = new int[StatCount];
            if (Target != null)
            {
                ArrayTarget = new int[] { Target.Attack, Target.Endurance, Target.Speed, Target.Magic };
            }
            else
            {
                ArrayValue = new int[] { ShownWeapon.GetTotalAttack(), ShownWeapon.GetTotalEndurance(), ShownWeapon.GetTotalSpeed(), ShownWeapon.GetTotalMagic() };
            }

            int[] ArrayMaximum = new int[]
            {
                ShownWeapon.Definition.AttackMaximum, OwnedWeapon.MaximumStat, OwnedWeapon.MaximumStat, ShownWeapon.Definition.MagicMaximum
            };

            for (int S = 0; S < StatCount; ++S)
            {
                int RowX = X + 0x4A;
                int RowY = Y + 0x60 + S * 0x10;
                bool IsAtMaximum = ArrayValue[S] >= ArrayMaximum[S];
                DrawGauge(g, RowX, RowY, LongGaugeWidth, ArrayValue[S], StatColor + S, IsAtMaximum);
                DrawValue(g, RowX - 4, RowY - 2, ArrayValue[S], ArrayValue[S] < ArrayTarget[S]);
                if (IsAtMaximum)
                {
                    DrawMaximumMark(g, RowX + 4, RowY + 3);
                }
            }
        }

        /// <summary>
        /// DrawWeaponElemTag: the five elements, the one the weapon strikes with lit and marked. Without Target, no build up is shown: the
        /// values are the ones it strikes with.
        /// </summary>
        private void DrawElements(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, Weapon Target)
        {
            int BestElement = ShownWeapon.Element;
            if (BestElement != OwnedWeapon.NoElement)
            {
                Interface.DrawSprite(g, Interface.WeaponStatusSheet, X + 6, Y + 0x25 + BestElement * 0x18, 0xD4, BestElement * 0x18 + 0x68, 0x2C, 0x18);
            }

            for (int E = 0; E < WeaponAttributes.ElementCount; ++E)
            {
                int RowX = X + 0x4A;
                int RowY = Y + 0x30 + E * 0x18;
                int Value = ShownWeapon.GetTotalAttribute(E);
                bool IsMissing = false;
                if (Target != null)
                {
                    Value = ShownWeapon.Attributes.GetValue(E);
                    IsMissing = Value < Target.Attributes.GetValue(E);
                }

                bool IsAtMaximum = Value >= OwnedWeapon.MaximumStat;
                DrawGauge(g, RowX, RowY, LongGaugeWidth, Value, ElementColor + E, IsAtMaximum);
                DrawValue(g, RowX - 4, RowY - 4, Value, IsMissing);
                if (IsAtMaximum)
                {
                    DrawMaximumMark(g, RowX + 2, RowY + 4);
                }
            }

            if (BestElement != OwnedWeapon.NoElement)
            {
                Interface.DrawSprite(g, Interface.WeaponStatusSheet, X + 0x8A, Y + 0x30 + BestElement * 0x18, 0xD4, 0x190, 0x42, 0x15, BrightSkyInterface.GetAlpha(0x6E));
            }
        }

        /// <summary>
        /// DrawWeaponVsMonster: the ten anti-monster values, five to a column.
        /// </summary>
        private void DrawFamilies(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, Weapon Target)
        {
            int FamilyCount = WeaponAttributes.AttributeCount - WeaponAttributes.ElementCount;
            for (int F = 0; F < FamilyCount; ++F)
            {
                int RowX = X + 0x22;
                if (F >= MonsterRowCount)
                {
                    RowX = X + 0x8A;
                }

                int RowY = Y + 0x30 + (F % MonsterRowCount) * 0x18;
                int Value = ShownWeapon.GetTotalAttribute(WeaponAttributes.ElementCount + F);
                bool IsMissing = false;
                if (Target != null)
                {
                    Value = ShownWeapon.Attributes.GetValue(WeaponAttributes.ElementCount + F);
                    IsMissing = Value < Target.Attributes.GetValue(WeaponAttributes.ElementCount + F);
                }

                bool IsAtMaximum = Value >= OwnedWeapon.MaximumStat;
                DrawGauge(g, RowX, RowY, ShortGaugeWidth, Value, MonsterColor + F, IsAtMaximum);
                DrawValue(g, RowX + 0x10, RowY - 8, Value, IsMissing);
                if (IsAtMaximum)
                {
                    DrawMaximumMark(g, RowX + 0x1E, RowY + 4);
                }
            }
        }

        /// <summary>
        /// DrawWeaponStatusWaku and WepStatusVolumeDraw: a frame around the value's share of 100, blue once it can't rise, and the four coloured
        /// gradient, in blocks 4 wide.
        /// </summary>
        private void DrawGauge(CustomSpriteBatch g, int X, int Y, int Width, int Value, int ColorIndex, bool IsAtMaximum)
        {
            int FillWidth = Math.Min(Value * Width / 100, Width);
            Color FrameColor = BrightSkyInterface.GetPlainColor(0x3B, 0x68, 0x56, BrightSkyInterface.FullIntensity);
            if (IsAtMaximum)
            {
                FrameColor = BrightSkyInterface.GetPlainColor(0x00, 0x00, 0xE6, BrightSkyInterface.FullIntensity);
            }

            Interface.FillBox(g, X - 1, Y - 1, FillWidth + 2, GaugeHeight + 2, FrameColor);

            Color TopLeft = GetGaugeColor(ColorIndex, 0);
            Color TopRight = GetGaugeColor(ColorIndex, 1);
            Color BottomLeft = GetGaugeColor(ColorIndex, 2);
            Color BottomRight = GetGaugeColor(ColorIndex, 3);
            for (int B = 0; B < FillWidth; B += GaugeBlockWidth)
            {
                float AcrossRatio = B / (float)FillWidth;
                Color TopColor = Color.Lerp(TopLeft, TopRight, AcrossRatio);
                Color BottomColor = Color.Lerp(BottomLeft, BottomRight, AcrossRatio);
                for (int R = 0; R < GaugeHeight; ++R)
                {
                    Interface.FillBox(g, X + B, Y + R, Math.Min(GaugeBlockWidth, FillWidth - B), 1, Color.Lerp(TopColor, BottomColor, R / (float)(GaugeHeight - 1)));
                }
            }
        }

        private Color GetGaugeColor(int ColorIndex, int Corner)
        {
            int PackedColor = ArrayGaugeColor[ColorIndex * 4 + Corner];
            return BrightSkyInterface.GetPlainColor(PackedColor >> 16, (PackedColor >> 8) & 0xFF, PackedColor & 0xFF, BrightSkyInterface.FullIntensity);
        }

        private void DrawValue(CustomSpriteBatch g, int RightX, int Y, int Value, bool IsMissing)
        {
            Color DigitColor = Color.White;
            if (IsMissing)
            {
                DigitColor = BrightSkyInterface.GetColor(0xDC, 0, 0, BrightSkyInterface.FullIntensity);
            }

            Interface.DrawNumber(g, Interface.WeaponStatusSheet, Value, RightX, Y, DigitU, DigitV, DigitWidth, DigitHeight, 2, DigitColor);
        }

        /// <summary>
        /// The WHP, a slash and its maximum over the gauge that starts at X: the maximum ends 30 further for each digit after its first, the slash
        /// stands 32 before that end.
        /// </summary>
        private void DrawWHPNumbers(CustomSpriteBatch g, int X, int Y, int WHP, int Maximum)
        {
            int MaximumRightX = X + (Maximum.ToString().Length - 1) * WHPDigitStep;
            int SlashX = MaximumRightX - WHPSlashOffset;
            Interface.DrawMenuNumber(g, Interface.WeaponStatusSheet, Maximum, MaximumRightX, Y, DigitU, DigitV, DigitWidth, DigitHeight, Color.White);
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, SlashX, Y, SlashU, DigitV, DigitWidth, DigitHeight - 1);
            Interface.DrawMenuNumber(g, Interface.WeaponStatusSheet, WHP, SlashX, Y, DigitU, DigitV, DigitWidth, DigitHeight, Color.White);
        }

        /// <summary>
        /// The ABS, a slash and the next level's over the gauge that starts at X: the maximum ends two digits further for each after its first, the
        /// slash touches its left side.
        /// </summary>
        private void DrawAbsNumbers(CustomSpriteBatch g, int X, int Y, int Abs, int Maximum)
        {
            int MaximumRightX = X + (Maximum.ToString().Length - 1) * DigitWidth * 2;
            int SlashX = Interface.DrawMenuNumber(g, Interface.WeaponStatusSheet, Maximum, MaximumRightX, Y, DigitU, DigitV, DigitWidth, DigitHeight, Color.White)
                - AbsSlashOffset;
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, SlashX, Y, SlashU, DigitV, DigitWidth, DigitHeight - 1);
            Interface.DrawNumber(g, Interface.WeaponStatusSheet, Abs, SlashX + AbsOverlap, Y, DigitU, DigitV, DigitWidth, DigitHeight, AbsOverlap, Color.White);
        }

        private void DrawMaximumMark(CustomSpriteBatch g, int X, int Y)
        {
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, X, Y, 0xF8, 0x158, 0x1E, 0xA);
        }
    }
}
