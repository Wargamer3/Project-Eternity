using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Max's status board as DrawMainUnitStatusBord draws it from the frame sheet: the life gauge and its numbers, the three active item slots
    /// with the turning cursor, the main weapon's panel on the left and the sub weapon's on the right, each with its WHP gauge, ABS gauge and
    /// WHP numbers, flashing once low. The board slides down from above and the sub weapon's panel in from the right as statusbar_rate goes to 1
    /// (SetStatusBar); the warning labels of CWarningGage2 blink under the gauges that run low once the board is in place.
    /// </summary>
    public class ActionStatusBoard
    {
        public const int ActiveItemCount = 3;

        private const int FrameDigitU = 0;
        private const int FrameDigitV = 0xE8;
        private const int FrameDigitSize = 12;
        private const int FrameDigitSpacing = 10;
        private const int LifeDigitCount = 5;
        private const float LowLifeRate = 0.2f;
        private const float LowWeaponRate = 0.2f;
        private const float WarningLifeRate = 0.3f;
        private const int FlashPulse = -64;
        private const float FlashStep = MathHelper.Pi / 16f;
        private const float CursorFadeIn = 1f / 6f;
        private const float CursorFadeOut = 1f / 3f;
        private const float CursorTurn = MathHelper.Pi / 180f;
        private const float CursorSize = 55f;
        private const int WarningCycle = 40;
        private const int WarningShownFrom = 20;

        /// <summary>
        /// Each of the three warnings (life, main weapon, sub weapon): the label (BROKEN once empty, CAUTION before) and its picture.
        /// </summary>
        private static readonly int[,] ArrayWarningLabel = { { 0xB7, 0x29, 0x13C, 0xEC, 0x13C, 0xEC }, { 0x112, 0x40, 0x13C, 0xD8, 0x13C, 0xEC },
            { 0x19B, 0x49, 0x13C, 0xD8, 0x13C, 0xEC } };

        /// <summary>
        /// CWarningGage2::Draw for WARNING_GAGE_LAYOUT_ROBO: the ridepod's life (nothing once it is empty) and its arm's WHP; -1 for no cell.
        /// </summary>
        private static readonly int[,] ArrayRidepodWarningLabel = { { 0x92, 0x26, -1, -1, 0x13C, 0xEC }, { 0x140, 0x21, 0x13C, 0xD8, 0x13C, 0xEC } };

        private static readonly int[,] ArrayRidepodWarningPicture = { { 0x85, 0xD, 0x1C, 0x24, -1, -1, 0xD2, 0xE2 },
            { 0x15C, 0x10, 0x1A, 0x16, 0xEE, 0xD4, 0xEE, 0xEA } };

        private static readonly int[,] ArrayWarningPicture = { { 0xAA, 0x10, 0x1C, 0x24, 0xD2, 0xE2, 0xD2, 0xE2 }, { 0x12E, 0xF, 0x1A, 0x36, 0x108, 0xCA, 0x122, 0xCA },
            { 0x1B7, 0x38, 0x1A, 0x16, 0xEE, 0xD4, 0xEE, 0xEA } };

        /// <summary>
        /// DrawMainUnitStatusBord's condition icons: the bits in the order drawn and the cell of each in status_icon (u, v).
        /// </summary>
        private static readonly int[] ArrayStatusMask =
        {
            ActionCharacterStatus.Poison, ActionCharacterStatus.Slow, ActionCharacterStatus.Stop, ActionCharacterStatus.Curse, ActionCharacterStatus.Power,
            ActionCharacterStatus.Stone, ActionCharacterStatus.Dry,
        };
        private static readonly int[] ArrayStatusGlyph = { 0, 0, 24, 24, 0, 24, 48, 0, 24, 0, 48, 24, 72, 0 };

        /// <summary>
        /// The magic sword's charges (DrawMainUnitStatusBord): up to seven 10 x 10 cells of the frame sheet in an arc left of the weapon panel, a
        /// charge in its element's cell (fire, ice, thunder, wind), an empty place at 0xD0, 0xD8, all faded with the board's slide.
        /// </summary>
        private static readonly int[] ArrayChargeX = new int[] { 270, 266, 270, 281, 296, 311, 322 };
        private static readonly int[] ArrayChargeY = new int[] { 18, 33, 48, 59, 63, 59, 48 };
        private static readonly int[] ArrayChargeU = new int[] { 218, 228, 218, 228 };
        private static readonly int[] ArrayChargeV = new int[] { 206, 206, 216, 216 };
        private const int ChargeSize = 10;
        private const int EmptyChargeU = 0xD0;
        private const int EmptyChargeV = 0xD8;

        public float StatusBarRate;
        public float StatusBarSpeed;
        public bool IsStatusBarShown;

        /// <summary>
        /// statusbar_show_old: whether the board showed when the menu opened, so leaving it puts the board back.
        /// </summary>
        private bool WasShownBeforeMenu;

        /// <summary>
        /// DngStatus.active_item and cursor_fade: the slot the cursor marks and how much of it shows.
        /// </summary>
        public int ActiveItem;
        private float CursorFade;
        private float CursorAngle;
        private float FlashPhase;
        private int WarningTime;
        private readonly bool[] ArrayWarning;
        private readonly float[] ArrayWarningRate;

        public ActionStatusBoard()
        {
            ArrayWarning = new bool[3];
            ArrayWarningRate = new float[3];
            Reset();
        }

        /// <summary>
        /// SetStatusBarNow(1) as a floor starts: the board in place at once.
        /// </summary>
        public void Reset()
        {
            StatusBarRate = 1f;
            StatusBarSpeed = 0f;
            IsStatusBarShown = true;
            WasShownBeforeMenu = true;
            ActiveItem = 0;
            CursorFade = 0f;
            CursorAngle = -MathHelper.Pi;
            FlashPhase = 0f;
            WarningTime = 0;
            for (int W = 0; W < ArrayWarning.Length; ++W)
            {
                ArrayWarning[W] = false;
                ArrayWarningRate[W] = 0f;
            }
        }

        /// <summary>
        /// Triangle opening the menu: the board out at once (SetStatusBarNow(0)) and WarningGage2's three warnings off.
        /// </summary>
        public void HideForMenu()
        {
            WasShownBeforeMenu = IsStatusBarShown;
            SetStatusBar(false, 1f);
            for (int W = 0; W < ArrayWarning.Length; ++W)
            {
                ArrayWarning[W] = false;
            }
        }

        /// <summary>
        /// Leaving the menu: SetStatusBarNow(1) when the board showed before it opened.
        /// </summary>
        public void ShowAfterMenu()
        {
            if (WasShownBeforeMenu)
            {
                SetStatusBar(true, 1f);
            }
        }

        /// <summary>
        /// SetStatusBar: show or hide the board at Speed a tick; a speed of 1 or more puts it in place at once.
        /// </summary>
        public void SetStatusBar(bool IsShown, float Speed)
        {
            IsStatusBarShown = IsShown;
            StatusBarSpeed = Speed;
            if (Speed >= 1f)
            {
                if (IsShown)
                {
                    StatusBarRate = 1f;
                }
                else
                {
                    StatusBarRate = 0f;
                }
            }
        }

        /// <summary>
        /// One tick: the slide (DngStep), the warning blink (CWarningGage2::Step) and what DrawMainUnitStatusBord moves each frame: the flash of
        /// low gauges, the cursor's turn and its fade, in while Max can act (CheckRunEvent) and out otherwise.
        /// </summary>
        public void Step(bool CanAct)
        {
            if (IsStatusBarShown)
            {
                if (StatusBarRate < 1f)
                {
                    StatusBarRate += StatusBarSpeed;
                }

                if (StatusBarRate > 1f)
                {
                    StatusBarRate = 1f;
                }

                ++WarningTime;
                if (WarningTime >= WarningCycle)
                {
                    WarningTime = 0;
                }
            }
            else
            {
                if (StatusBarRate > 0f)
                {
                    StatusBarRate -= StatusBarSpeed;
                }

                if (StatusBarRate < 0f)
                {
                    StatusBarRate = 0f;
                }
            }

            FlashPhase += FlashStep;
            if (FlashPhase > 0f)
            {
                FlashPhase -= MathHelper.Pi;
            }

            // The game takes the angle back by four turns rather than one once it passes half a turn.
            CursorAngle += CursorTurn;
            if (CursorAngle > MathHelper.Pi)
            {
                CursorAngle -= 8f * MathHelper.Pi;
            }

            if (CanAct)
            {
                CursorFade = Math.Min(1f, CursorFade + CursorFadeIn);
            }
            else
            {
                CursorFade = Math.Max(0f, CursorFade - CursorFadeOut);
            }
        }

        /// <summary>
        /// The board for the character's life, its three active items (an icon of itemicon, or -1 for an empty slot, and how many), the magic
        /// sword's charges (Monica's: how many the sword holds, how many it keeps and their element, -1 for none) and its two weapons (an icon of
        /// wepicon, or -1 when none, with WHP now and at most and ABS now and at most).
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface, int Life, int MaximumLife, int[] ArrayItemIcon, int[] ArrayItemCount,
            int MagicSwordMaximum, int MagicSwordCharges, int MagicSwordElement, int MainIcon, int MainWHP, int MainMaximumWHP, int MainABS,
            int MainMaximumABS, int SubIcon, int SubWHP, int SubMaximumWHP, int SubABS, int SubMaximumABS)
        {
            float Rate = StatusBarRate;
            int WeaponY = (int)(80f * Rate) - 72;
            int LifeY = WeaponY;
            int WeaponX = 280;
            int SubWeaponX = 580 - (int)(300f * Rate);
            int SubWeaponY = 8;
            float LifeRate = GetRate(Life, MaximumLife);
            float MainRate = GetWeaponRate(MainWHP, MainMaximumWHP);
            float SubRate = GetWeaponRate(SubWHP, SubMaximumWHP);
            float Flash = (float)Math.Sin(FlashPhase);
            Color White = BrightSkyInterface.GetAlpha(0x80);

            Interface.Begin(g, false);
            Interface.DrawRect(g, Interface.FrameSheet, 24, LifeY, 203, 21, 0, 0x8C, White);
            Interface.DrawRect(g, Interface.FrameSheet, 212, LifeY + 14, 12, 12, 0x78, 0xE8, White);
            Interface.DrawRect(g, Interface.FrameSheet, 48, LifeY + 18, 149, 47, 0xEC, 0, White);
            for (int I = 0; I < ActiveItemCount; ++I)
            {
                if (ArrayItemIcon[I] >= 0 && ArrayItemCount[I] > 0)
                {
                    Rectangle Cell = BrightSky2Interface.GetIconCell(ArrayItemIcon[I]);
                    Interface.DrawStretch(g, Interface.ItemIconSheet, 54 + 42 * I, LifeY + 20, 28, 35, Cell.X, Cell.Y, Cell.Width, Cell.Height, White);
                }
            }

            g.End();

            DrawActiveItemCursor(g, Interface, ActiveItem * 42 + 68, LifeY + 38);

            Interface.Begin(g, false);
            for (int I = 0; I < ActiveItemCount; ++I)
            {
                if (ArrayItemCount[I] > 1)
                {
                    Interface.DrawNumber(g, Interface.FrameSheet, I * 41 + 64, LifeY + 45, ArrayItemCount[I], FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, 2,
                        true, FrameDigitSpacing, White);
                }
            }

            DrawMagicSword(g, Interface, MagicSwordMaximum, MagicSwordCharges, MagicSwordElement, Rate);

            int Red = 0x80;
            int Green = 0x80;
            int Blue = 0x80;
            if (LifeRate < LowLifeRate)
            {
                int Pulse = (int)(FlashPulse * Flash);
                Red += Pulse;
                Green -= Pulse;
                Blue -= Pulse;
            }

            if (Life > 0)
            {
                int Width = (int)(171f * LifeRate);
                int TopRight = Math.Max(50, Width + 45);
                int BottomRight = Math.Min(211, Width + 45);
                Interface.DrawGaugeStrip(g, Interface.FrameSheet, LifeY + 6, 5, 50, TopRight, 45, BottomRight, 0x46, 0xA2, 5,
                    BrightSkyInterface.GetColor(Red, Green, Blue, 0x80));
            }

            Interface.DrawNumber(g, Interface.FrameSheet, 161, LifeY + 14, Life, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, true,
                FrameDigitSpacing, White);
            Interface.DrawNumber(g, Interface.FrameSheet, 221, LifeY + 14, MaximumLife, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount,
                false, FrameDigitSpacing, White);

            Color MainColor = GetWeaponColor(MainRate, MainWHP, Flash);
            Interface.DrawRect(g, Interface.FrameSheet, WeaponX, WeaponY, 148, 50, 0xEC, 0x2E, MainColor);
            Interface.DrawRect(g, Interface.FrameSheet, WeaponX + 64, WeaponY + 19, 12, 12, 0x78, 0xE8, MainColor);
            if (MainIcon >= 0)
            {
                Rectangle Cell = BrightSky2Interface.GetIconCell(MainIcon);
                Interface.DrawStretch(g, Interface.WeaponIconSheet, WeaponX + 4, WeaponY + 10, 28, 35, Cell.X, Cell.Y, Cell.Width, Cell.Height, MainColor);
                if (MainWHP <= 0)
                {
                    Interface.DrawRect(g, Interface.FrameSheet, WeaponX + 20, WeaponY + 28, 14, 16, 0x50, 0xBA, MainColor);
                }
            }

            int NumberX = WeaponX + 76;
            Interface.DrawNumber(g, Interface.FrameSheet, NumberX - 61, WeaponY + 19, MainWHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount,
                true, FrameDigitSpacing, MainColor);
            Interface.DrawNumber(g, Interface.FrameSheet, NumberX - 4, WeaponY + 19, MainMaximumWHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize,
                LifeDigitCount, false, FrameDigitSpacing, MainColor);
            DrawWeaponGauges(g, Interface, WeaponX + 36, WeaponY + 5, WeaponX + 38, WeaponY + 10, GetRate(MainWHP, MainMaximumWHP),
                GetRate(MainABS, MainMaximumABS), White);

            Color SubColor = GetWeaponColor(SubRate, SubWHP, Flash);
            Interface.DrawRect(g, Interface.FrameSheet, SubWeaponX + 58, SubWeaponY + 9, 148, 50, 0xEC, 0x60, SubColor);
            Interface.DrawRect(g, Interface.FrameSheet, SubWeaponX + 129, SubWeaponY + 28, 12, 12, 0x78, 0xE8, SubColor);
            if (SubIcon >= 0)
            {
                Rectangle Cell = BrightSky2Interface.GetIconCell(SubIcon);
                Interface.DrawStretch(g, Interface.WeaponIconSheet, SubWeaponX + 170, SubWeaponY + 10, 28, 35, Cell.X, Cell.Y, Cell.Width, Cell.Height, SubColor);

                // The game draws the sub weapon's broken mark at the main panel's height.
                if (SubWHP <= 0)
                {
                    Interface.DrawRect(g, Interface.FrameSheet, SubWeaponX + 186, WeaponY + 28, 14, 16, 0x50, 0xBA, SubColor);
                }
            }

            // The sub weapon's gauges keep the colour the panel's sprites set, as the game's do.
            DrawWeaponGauges(g, Interface, SubWeaponX + 74, SubWeaponY + 47, SubWeaponX + 76, SubWeaponY + 52, GetRate(SubWHP, SubMaximumWHP),
                GetRate(SubABS, SubMaximumABS), SubColor);
            NumberX = SubWeaponX + 142;
            Interface.DrawNumber(g, Interface.FrameSheet, NumberX - 61, SubWeaponY + 28, SubWHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount,
                true, FrameDigitSpacing, SubColor);
            Interface.DrawNumber(g, Interface.FrameSheet, NumberX - 4, SubWeaponY + 28, SubMaximumWHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize,
                LifeDigitCount, false, FrameDigitSpacing, SubColor);

            if (Rate >= 1f)
            {
                ArrayWarning[0] = LifeRate < WarningLifeRate;
                ArrayWarning[1] = MainRate < LowWeaponRate;
                ArrayWarning[2] = SubRate < LowWeaponRate;
                ArrayWarningRate[0] = LifeRate;
                ArrayWarningRate[1] = MainRate;
                ArrayWarningRate[2] = SubRate;
                DrawWarnings(g, Interface, ArrayWarningLabel, ArrayWarningPicture);
            }

            g.End();
        }

        /// <summary>
        /// The conditions' icons of the status board (status_icon, 24 x 24 cells) in a row from (24, 74), 26 apart, at the board's alpha.
        /// </summary>
        public void DrawStatusIcons(CustomSpriteBatch g, BrightSky2Interface Interface, int StatusFlags)
        {
            if (StatusFlags == 0 || Interface.StatusIconSheet == null)
            {
                return;
            }

            Color IconColor = BrightSkyInterface.GetColor(0x80, 0x80, 0x80, (int)(128f * StatusBarRate));
            int X = 24;
            Interface.Begin(g, false);
            for (int S = 0; S < ArrayStatusMask.Length; ++S)
            {
                if ((StatusFlags & ArrayStatusMask[S]) != 0)
                {
                    Interface.DrawRect(g, Interface.StatusIconSheet, X, 74, 24, 24, ArrayStatusGlyph[S * 2], ArrayStatusGlyph[S * 2 + 1], IconColor);
                    X += 26;
                }
            }

            g.End();
        }

        /// <summary>
        /// DrawRoboUnitStatusBord: the ridepod's board, its life on the left with its energy pack's icon (wepicon), the drum counter of the arm's
        /// ABS in the middle and the arm's panel on the right (its icon, WHP gauge and numbers, flashing as a weapon's panel when low), the
        /// warnings of its life and its arm.
        /// </summary>
        public void DrawRidepod(CustomSpriteBatch g, BrightSky2Interface Interface, int Life, int MaximumLife, int PackIcon, int ArmIcon, int ArmWHP,
            int ArmMaximumWHP, int ArmABS)
        {
            float Rate = StatusBarRate;
            int Y = (int)(80f * Rate) - 72;
            float LifeRate = GetRate(Life, MaximumLife);
            float ArmRate = GetRate(ArmWHP, ArmMaximumWHP);
            float Flash = (float)Math.Sin(FlashPhase);
            Color White = BrightSkyInterface.GetAlpha(0x80);
            Color ArmColor = GetWeaponColor(ArmRate, ArmWHP, Flash);

            Interface.Begin(g, false);
            Interface.DrawRect(g, Interface.FrameSheet, 186, Y + 8, 42, 22, 0xC0, 0, White);
            Interface.DrawRect(g, Interface.FrameSheet, 219, Y, 96, 46, 0x120, 0x92, White);
            Interface.DrawRect(g, Interface.FrameSheet, 16, Y, 192, 42, 0, 0, White);
            Interface.DrawRect(g, Interface.FrameSheet, 320, Y, 176, 40, 0, 0x2A, ArmColor);
            Interface.DrawRect(g, Interface.FrameSheet, 106, Y + 20, 12, 12, 0x78, 0xE8, White);
            Interface.DrawRect(g, Interface.FrameSheet, 420, Y + 18, 12, 12, 0x78, 0xE8, ArmColor);
            if (PackIcon >= 0)
            {
                Rectangle Cell = BrightSky2Interface.GetIconCell(PackIcon);
                Interface.DrawStretch(g, Interface.WeaponIconSheet, 22, Y + 6, 28, 35, Cell.X, Cell.Y, Cell.Width, Cell.Height, White);
            }

            if (ArmIcon >= 0)
            {
                Rectangle Cell = BrightSky2Interface.GetIconCell(ArmIcon);
                Interface.DrawStretch(g, Interface.WeaponIconSheet, 460, Y + 6, 28, 35, Cell.X, Cell.Y, Cell.Width, Cell.Height, ArmColor);
            }

            int Width = (int)(141f * LifeRate);
            int TopRight = Width + 58;
            int BottomRight = Math.Min(196, TopRight);
            Interface.DrawGaugeStrip(g, Interface.FrameSheet, Y + 5, 4, 62, TopRight, 58, BottomRight, 0x50, 0xB4, 5, White);
            int ArmRight = (int)(107f * ArmRate) + 337;
            Interface.DrawGaugeStrip(g, Interface.FrameSheet, Y + 8, 4, 337, ArmRight, 337, ArmRight, 0x46, 0xB2, 4, ArmColor);

            Interface.DrawNumber(g, Interface.FrameSheet, 370, Y + 18, ArmWHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, true,
                FrameDigitSpacing, ArmColor);
            Interface.DrawNumber(g, Interface.FrameSheet, 430, Y + 18, ArmMaximumWHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount,
                false, FrameDigitSpacing, ArmColor);
            Interface.DrawNumber(g, Interface.FrameSheet, 56, Y + 20, Life, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, true,
                FrameDigitSpacing, White);
            Interface.DrawNumber(g, Interface.FrameSheet, 116, Y + 20, MaximumLife, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, false,
                FrameDigitSpacing, White);
            DrawDrumCounter(g, Interface, 230, Y + 19, ArmABS);
            Interface.DrawRect(g, Interface.FrameSheet, Width + 57, Y - 3, 8, 24, 0xB0, 0x2A, White);

            if (Rate >= 1f)
            {
                ArrayWarning[0] = LifeRate < WarningLifeRate;
                ArrayWarning[1] = ArmRate < LowWeaponRate;
                ArrayWarning[2] = false;
                ArrayWarningRate[0] = LifeRate;
                ArrayWarningRate[1] = ArmRate;
                DrawWarnings(g, Interface, ArrayRidepodWarningLabel, ArrayRidepodWarningPicture);
            }

            g.End();
        }

        /// <summary>
        /// DrawMonsterUnitStatusBord: Monica's monster form's board, drawn only once the status bar is all in: Monica's life on the left (the
        /// gauge 176 wide, its top row 8 to the right of its bottom), the badge's WHP (137 wide, its bottom row 4 longer) and its ABS (3 high)
        /// on the right, the life's warning. The WHP numbers are where SCUS_972.13 prints them (0xBE564 and 0xBE5A8): the WHP left at 0x163
        /// from the left, its maximum right-aligned in five digits from 0x160, about the slash at 0x177.
        /// </summary>
        public void DrawMonster(CustomSpriteBatch g, BrightSky2Interface Interface, int Life, int MaximumLife, int WHP, int MaximumWHP, float ABS, float MaximumABS)
        {
            if (StatusBarRate < 1f)
            {
                return;
            }

            float LifeRate = GetRate(Life, MaximumLife);
            float WHPRate = GetRate(WHP, MaximumWHP);
            float ABSRate = 0f;
            if (MaximumABS > 0f)
            {
                ABSRate = ABS / MaximumABS;
            }

            Color White = BrightSkyInterface.GetAlpha(0x80);
            Interface.Begin(g, false);
            Interface.DrawRect(g, Interface.FrameSheet, 0x10, 8, 0xCA, 0x16, 0, 0x52, White);
            Interface.DrawRect(g, Interface.FrameSheet, 0x12C, 8, 0xC8, 0x24, 0, 0x68, White);
            Interface.DrawRect(g, Interface.FrameSheet, 0xA2, 0x18, FrameDigitSize, FrameDigitSize, 0x78, 0xE8, White);
            Interface.DrawRect(g, Interface.FrameSheet, 0x177, 0x1D, FrameDigitSize, FrameDigitSize, 0x78, 0xE8, White);

            int LifeRight = (int)(176f * LifeRate) + 0x20;
            Interface.DrawGaugeStrip(g, Interface.FrameSheet, 0xE, 5, 0x28, LifeRight, 0x20, Math.Min(0xC8, LifeRight), 0x46, 0xA2, 5, White);
            int WHPRight = (int)(137f * WHPRate) + 0x157;
            Interface.DrawGaugeStrip(g, Interface.FrameSheet, 0xD, 5, 0x153, WHPRight, 0x157, Math.Min(0x1E1, WHPRight + 4), 0x46, 0xA8, 4, White);
            int ABSRight = (int)(137f * ABSRate) + 0x157;
            Interface.DrawGaugeStrip(g, Interface.FrameSheet, 0x14, 3, 0x157, ABSRight, 0x157, ABSRight, 0x46, 0xB6, 4, White);

            Interface.DrawNumber(g, Interface.FrameSheet, 0x6E, 0x18, Life, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, true,
                FrameDigitSpacing, White);
            Interface.DrawNumber(g, Interface.FrameSheet, 0xAC, 0x18, MaximumLife, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, false,
                FrameDigitSpacing, White);
            Interface.DrawNumber(g, Interface.FrameSheet, 0x160, 0x1D, MaximumWHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, true,
                FrameDigitSpacing, White);
            Interface.DrawNumber(g, Interface.FrameSheet, 0x163, 0x1D, WHP, FrameDigitU, FrameDigitV, FrameDigitSize, FrameDigitSize, LifeDigitCount, false,
                FrameDigitSpacing, White);

            ArrayWarning[0] = LifeRate < WarningLifeRate;
            ArrayWarning[1] = false;
            ArrayWarning[2] = false;
            ArrayWarningRate[0] = LifeRate;
            DrawWarnings(g, Interface, ArrayWarningLabel, ArrayWarningPicture);
            g.End();
        }

        /// <summary>
        /// DrawDrumCounter: five digits of the frame sheet's row, leading zeros shown, 15 apart.
        /// </summary>
        private static void DrawDrumCounter(CustomSpriteBatch g, BrightSky2Interface Interface, int X, int Y, int Value)
        {
            Color White = BrightSkyInterface.GetAlpha(0x80);
            int Divisor = 10000;
            for (int D = 0; D < 5; ++D)
            {
                int Digit = Value / Divisor;
                Value -= Digit * Divisor;
                Divisor /= 10;
                Interface.DrawRect(g, Interface.FrameSheet, X + 15 * D, Y, FrameDigitSize, FrameDigitSize, Digit * FrameDigitSize, FrameDigitV, White);
            }
        }

        private static float GetRate(int Value, int Maximum)
        {
            if (Maximum <= 0)
            {
                return 0f;
            }

            return Value / (float)Maximum;
        }

        /// <summary>
        /// A weapon's share of its WHP. An empty hand is never low: 0 of 0 is the console's greatest number.
        /// </summary>
        private static float GetWeaponRate(int WHP, int MaximumWHP)
        {
            if (MaximumWHP <= 0)
            {
                return 1f;
            }

            return GetRate(WHP, MaximumWHP);
        }

        /// <summary>
        /// A weapon panel's colour: red flashing once its WHP is gone, dimming in and out below a fifth, plain otherwise.
        /// </summary>
        private static Color GetWeaponColor(float WHPRate, int WHP, float Flash)
        {
            if (WHPRate >= LowWeaponRate)
            {
                return BrightSkyInterface.GetAlpha(0x80);
            }

            int Pulse = (int)(FlashPulse * Flash);
            if (WHP <= 0)
            {
                return BrightSkyInterface.GetColor(0x80 + Pulse, 0x80 - Pulse, 0x80 - Pulse, 0x80);
            }

            return BrightSkyInterface.GetColor(0x80 - Pulse, 0x80 - Pulse, 0x80 - Pulse, 0x80);
        }

        /// <summary>
        /// The WHP gauge (95 wide at its fullest, 4 high) and the ABS gauge under it (3 high).
        /// </summary>
        private static void DrawWeaponGauges(CustomSpriteBatch g, BrightSky2Interface Interface, int WHPLeft, int WHPTop, int ABSLeft, int ABSTop, float WHPRate,
            float ABSRate, Color GaugeColor)
        {
            int WHPRight = WHPLeft + (int)(95f * WHPRate);
            Interface.DrawGaugeStrip(g, Interface.FrameSheet, WHPTop, 4, WHPLeft, WHPRight, WHPLeft, WHPRight, 0x46, 0xB2, 4, GaugeColor);
            int ABSRight = ABSLeft + (int)(95f * ABSRate);
            Interface.DrawGaugeStrip(g, Interface.FrameSheet, ABSTop, 3, ABSLeft, ABSRight, ABSLeft, ABSRight, 0x46, 0xB6, 4, GaugeColor);
        }

        private static void DrawMagicSword(CustomSpriteBatch g, BrightSky2Interface Interface, int MagicSwordMaximum, int MagicSwordCharges,
            int MagicSwordElement, float Rate)
        {
            Color ChargeColor = BrightSkyInterface.GetColor(0x80, 0x80, 0x80, (int)(128f * Rate));
            for (int C = 0; C < MagicSwordMaximum && C < ArrayChargeX.Length; ++C)
            {
                if (C < MagicSwordCharges && MagicSwordElement >= 0 && MagicSwordElement < ArrayChargeU.Length)
                {
                    Interface.DrawRect(g, Interface.FrameSheet, ArrayChargeX[C], ArrayChargeY[C], ChargeSize, ChargeSize, ArrayChargeU[MagicSwordElement],
                        ArrayChargeV[MagicSwordElement], ChargeColor);
                }
                else
                {
                    Interface.DrawRect(g, Interface.FrameSheet, ArrayChargeX[C], ArrayChargeY[C], ChargeSize, ChargeSize, EmptyChargeU, EmptyChargeV, ChargeColor);
                }
            }
        }

        /// <summary>
        /// DrawActiveItemCursor: the ring of the frame sheet, 55 wide, turning around the active slot and added to the screen at its fade.
        /// </summary>
        private void DrawActiveItemCursor(CustomSpriteBatch g, BrightSky2Interface Interface, int X, int Y)
        {
            int Alpha = (int)(128f * CursorFade);
            if (Alpha <= 0)
            {
                return;
            }

            Interface.Begin(g, true);
            Interface.DrawTurned(g, Interface.FrameSheet, new Vector2(X - 0.5f, Y - 0.5f), CursorSize, CursorSize, new Rectangle(0x84, 0xCA, 0x35, 0x35), CursorAngle,
                BrightSkyInterface.GetAlpha(Alpha));
            g.End();
        }

        /// <summary>
        /// CWarningGage2::Draw: the second half of every 40 ticks, the label and the picture of each gauge running low.
        /// </summary>
        private void DrawWarnings(CustomSpriteBatch g, BrightSky2Interface Interface, int[,] ArrayLabel, int[,] ArrayPicture)
        {
            if (WarningTime < WarningShownFrom)
            {
                return;
            }

            Color White = BrightSkyInterface.GetAlpha(0x80);
            for (int W = 0; W < ArrayWarning.Length && W < ArrayLabel.GetLength(0); ++W)
            {
                if (!ArrayWarning[W])
                {
                    continue;
                }

                int Column = 4;
                if (ArrayWarningRate[W] == 0f)
                {
                    Column = 2;
                }

                if (ArrayLabel[W, Column] < 0)
                {
                    continue;
                }

                Interface.DrawRect(g, Interface.FrameSheet, ArrayLabel[W, 0], ArrayLabel[W, 1], 0x44, 0x14, ArrayLabel[W, Column], ArrayLabel[W, Column + 1], White);
                Interface.DrawRect(g, Interface.FrameSheet, ArrayPicture[W, 0], ArrayPicture[W, 1], ArrayPicture[W, 2], ArrayPicture[W, 3], ArrayPicture[W, Column + 2],
                    ArrayPicture[W, Column + 3], White);
            }
        }
    }
}
