using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The dungeon HUD as topStatusInfo, BtStatusErrDraw and the attack gauge draw it: HP and WHP gauges with the ABS bar, the water drops,
    /// the three quick-use slots, the floor plate, the ailment plates, the weapon box and the attack gauge. As a floor starts the top slides
    /// down into place while the weapon box and the attack gauge fade in (rogoY3), and a hit shakes the top up and down (hud_shake_y).
    /// </summary>
    public class DungeonHud
    {
        /// <summary>
        /// rogoY3: where it rests, where a floor's start puts it and how far it moves a tick. topStatusInfo and BtStatusErrDraw draw 10 above
        /// it; the weapon box and the attack gauge take it plus 0x60 as their alpha.
        /// </summary>
        public const int SlideRestY = 0x20;
        public const int SlideStartY = -0x60;
        public const int SlideStep = 2;
        private const int StatusOffsetY = 10;
        private const int BottomAlphaOffset = 0x60;
        private const int GaugeX = 0x30;
        private const int GaugeFillX = 0x33;
        private const int GaugeIconX = 0x20;
        private const float HPGaugeScale = 0.74f;
        private const float WHPGaugeScale = 1.4949495f;
        private const float LowRatio = 0.2f;
        private const float AlarmRatio = 0.15f;
        private const int WaterPerDrop = 10;
        private const int DropSpacing = 18;
        private const int DropAlpha = 0x50;
        private const int QuickSlotX = 0x126;
        private const int QuickSlotSpacing = 40;
        private const int FloorPlateX = 0x1FC;
        private const int AilmentPlateX = 430;
        private const int AttackGaugeX = 0x28;
        private const int AttackGaugeY = 480 - 0x34;
        private const int AttackGaugeFlashTicks = 10;
        private const float MaximumGauge = 100f;

        private readonly BrightSkyInterface Interface;

        private float AlarmTime;
        private int AttackGaugeFlashTicksLeft;
        private float LastGauge;
        private int StatusY;

        public int SlideY;

        public DungeonHud(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            SlideY = SlideRestY;
            StatusY = SlideRestY - StatusOffsetY;
        }

        /// <summary>
        /// Go dungeon: the HUD starts out of sight above the screen.
        /// </summary>
        public void StartSlide()
        {
            SlideY = SlideStartY;
        }

        /// <summary>
        /// The weapon box's and the attack gauge's alpha: 0 out of sight, 0x80 at rest.
        /// </summary>
        public int GetBottomAlpha()
        {
            return Math.Max(0, Math.Min(BrightSkyInterface.FullIntensity, SlideY + BottomAlphaOffset));
        }

        /// <summary>
        /// One game tick: the HUD slides 2 lower until it rests, the low-value pulse turns by pi/30, and the attack gauge flashes for 10 ticks
        /// once it fills.
        /// </summary>
        public void Update(DungeonPlayer Player)
        {
            if (SlideY < SlideRestY)
            {
                SlideY += SlideStep;
            }

            AlarmTime += MathHelper.Pi / 30f;
            if (AlarmTime >= MathHelper.Pi)
            {
                AlarmTime -= MathHelper.Pi;
            }

            if (AttackGaugeFlashTicksLeft > 0)
            {
                --AttackGaugeFlashTicksLeft;
            }

            if (Player.Gauge >= MaximumGauge && LastGauge < MaximumGauge)
            {
                AttackGaugeFlashTicksLeft = AttackGaugeFlashTicks;
            }

            LastGauge = Player.Gauge;
        }

        public void Draw(CustomSpriteBatch g, DungeonPlayer Player, ItemPack Pack, int SelectedQuickSlot, int FloorNumber, bool IsBossFloor)
        {
            int BottomAlpha = GetBottomAlpha();
            StatusY = SlideY - StatusOffsetY + Player.HudShakeY;
            DrawAttackGauge(g, Player.Gauge, BottomAlpha);
            DrawHPGauge(g, Player.HP, Player.MaximumHP);
            DrawWHPGauge(g, Player.Weapon);
            DrawWater(g, Player.Water, Player.MaximumWater);
            DrawQuickSlots(g, Pack, SelectedQuickSlot);
            DrawFloorPlate(g, FloorNumber, IsBossFloor);
            DrawWeaponBox(g, Player.Weapon, BottomAlpha);
            DrawAilments(g, Player);
        }

        /// <summary>
        /// statusAlarmRate: the sprite parts of a gauge at 20% or less pulse between 64 and 192.
        /// </summary>
        private int GetPartAlpha(float Ratio)
        {
            if (Ratio > LowRatio)
            {
                return BrightSkyInterface.FullIntensity;
            }

            return (int)(192 - 128 * Math.Sin(AlarmTime));
        }

        private void DrawHPGauge(CustomSpriteBatch g, int HP, int MaximumHP)
        {
            float Ratio = HP / (float)Math.Max(1, MaximumHP);
            int Length = Math.Max(2, (int)(HPGaugeScale * MaximumHP));
            int CellCount = Math.Max(2, (Length >> 2) + 1);
            int PartAlpha = GetPartAlpha(Ratio);

            Interface.DrawSprite(g, Interface.ItemPackSheet, GaugeIconX, StatusY, 0x40, 0xA0, 16, 16, BrightSkyInterface.GetAlpha(PartAlpha));
            DrawGaugeFrame(g, StatusY, CellCount, PartAlpha);
            DrawGaugeFill(g, StatusY, CellCount, Ratio, BrightSkyInterface.GetPlainColor(0x40, 0xC1, 0x82, 0x80), BrightSkyInterface.GetPlainColor(0x00, 0x81, 0xFF, 0x80));
            DrawValues(g, (CellCount - 1) * 4 + 0x38, StatusY + 7, HP, MaximumHP, PartAlpha);
        }

        /// <summary>
        /// The WHP gauge sits under the HP gauge, with the weapon's ABS as a thin bar along its bottom.
        /// </summary>
        private void DrawWHPGauge(CustomSpriteBatch g, OwnedWeapon Weapon)
        {
            int Y = StatusY + 0x11;
            float Ratio = Weapon.WHP / Math.Max(1, Weapon.MaximumWHP);
            int Length = Math.Max(2, (int)(WHPGaugeScale * Weapon.MaximumWHP));
            int CellCount = (Length >> 2) + 2;
            int PartAlpha = GetPartAlpha(Ratio);

            Interface.DrawSprite(g, Interface.ItemPackSheet, GaugeIconX, StatusY + 0x10, 0x40, 0xB0, 16, 16, BrightSkyInterface.GetAlpha(PartAlpha));
            DrawGaugeFrame(g, Y, CellCount, PartAlpha);
            DrawGaugeFill(g, Y, CellCount, Ratio, BrightSkyInterface.GetPlainColor(0xFF, 0x80, 0x00, 0x80), BrightSkyInterface.GetPlainColor(0xFF, 0x20, 0x00, 0x80));
            DrawValues(g, (CellCount - 1) * 4 + 0x38, StatusY + 0x18, (int)Math.Ceiling(Weapon.WHP), Weapon.MaximumWHP, PartAlpha);

            int AbsBarWidth = (int)(WHPGaugeScale * Weapon.MaximumWHP) - 1;
            int AbsBarY = ((StatusY + 31) >> 1) * 2;
            Interface.FillBox(g, 52, AbsBarY, AbsBarWidth, 2, BrightSkyInterface.GetPlainColor(0x40, 0x40, 0x40, 0x80));
            int AbsForNextLevel = Math.Max(1, Weapon.AbsForNextLevel);
            int AbsFillWidth = (int)(Math.Min(Weapon.Abs, AbsForNextLevel) * AbsBarWidth / (float)AbsForNextLevel) - 1;
            Interface.FillBox(g, 52, AbsBarY, AbsFillWidth, 2, BrightSkyInterface.GetPlainColor(0x00, 0xA2, 0xFF, 0x80));
        }

        /// <summary>
        /// A gauge frame of 4-pixel pieces: left cap, middles, right cap.
        /// </summary>
        private void DrawGaugeFrame(CustomSpriteBatch g, int Y, int CellCount, int PartAlpha)
        {
            Color PartColor = BrightSkyInterface.GetAlpha(PartAlpha);
            Interface.DrawSprite(g, Interface.ItemPackSheet, GaugeX, Y, 0x68, 0x70, 4, 16, PartColor);
            for (int C = 0; C < CellCount - 2; ++C)
            {
                Interface.DrawSprite(g, Interface.ItemPackSheet, GaugeX + 4 + 4 * C, Y, 0x6C, 0x70, 4, 16, PartColor);
            }

            Interface.DrawSprite(g, Interface.ItemPackSheet, (CellCount - 1) * 4 + GaugeX, Y, 0x70, 0x70, 4, 16, PartColor);
        }

        /// <summary>
        /// StatusBarFill: the trough is 5 pixels shorter than the frame. Above 20% the gauge keeps its own colours, then turns pink, then red at 15%.
        /// </summary>
        private void DrawGaugeFill(CustomSpriteBatch g, int Y, int CellCount, float Ratio, Color LeftColor, Color RightColor)
        {
            int TroughLength = CellCount * 4 - 5;
            int FillLength = (int)MathHelper.Clamp((int)(TroughLength * Ratio), 0, TroughLength);

            if (Ratio <= AlarmRatio)
            {
                LeftColor = BrightSkyInterface.GetPlainColor(0xFF, 0x00, 0x00, (int)(192 - 128 * Math.Sin(AlarmTime)));
                RightColor = BrightSkyInterface.GetPlainColor(0x3F, 0x00, 0x00, 0x80);
            }
            else if (Ratio <= LowRatio)
            {
                LeftColor = BrightSkyInterface.GetPlainColor(0xFF, 0x00, 0xC6, 0x80);
                RightColor = BrightSkyInterface.GetPlainColor(0x3F, 0x00, 0x31, 0x80);
            }

            Interface.DrawGradient(g, GaugeFillX, Y + 4, FillLength, 7, LeftColor, RightColor);
        }

        /// <summary>
        /// ValuePrint: the current value, a slash and the maximum, in 12-pixel digits set 10 pixels apart. Two digits at least.
        /// </summary>
        private void DrawValues(CustomSpriteBatch g, int X, int Y, int Value, int MaximumValue, int PartAlpha)
        {
            Color DigitColor = BrightSkyInterface.GetAlpha(PartAlpha);
            int NextX = DrawStatusValue(g, X, Y, Value, DigitColor);
            Interface.DrawSprite(g, Interface.StayFrameSheet, NextX, Y, 0x78, 0xB0, 12, 12, DigitColor);
            DrawStatusValue(g, NextX + 10, Y, MaximumValue, DigitColor);
        }

        private int DrawStatusValue(CustomSpriteBatch g, int X, int Y, int Value, Color DigitColor)
        {
            int ShownValue = Math.Max(0, Math.Min(999, Value));
            int DigitCount = 2;
            if (ShownValue >= 100)
            {
                DigitCount = 3;
            }

            int Divisor = 1;
            for (int D = 1; D < DigitCount; ++D)
            {
                Divisor *= 10;
            }

            for (int D = 0; D < DigitCount; ++D)
            {
                int Digit = (ShownValue / Divisor) % 10;
                Interface.DrawSprite(g, Interface.StayFrameSheet, X + D * 10, Y, Digit * 12, 0xB0, 12, 12, DigitColor);
                Divisor /= 10;
            }

            return X + DigitCount * 10;
        }

        /// <summary>
        /// One socket per 10 maximum water (an end piece for the rest), a full drop per 10 water and a smaller drop for what remains.
        /// </summary>
        private void DrawWater(CustomSpriteBatch g, float Water, float MaximumWater)
        {
            int Y = StatusY + 0x22;
            int MaximumDrops = (int)MaximumWater / WaterPerDrop;
            int PartAlpha = BrightSkyInterface.FullIntensity;
            if (Water < MaximumWater * AlarmRatio)
            {
                PartAlpha = (int)(192 - 128 * Math.Sin(AlarmTime));
            }

            Color PartColor = BrightSkyInterface.GetAlpha(PartAlpha);
            Interface.DrawSprite(g, Interface.ItemPackSheet, GaugeIconX, Y, 0x64, 0x84, 0x12, 0x14, PartColor);
            for (int D = 0; D < MaximumDrops; ++D)
            {
                Interface.DrawSprite(g, Interface.ItemPackSheet, 0x32 + DropSpacing * D, Y, 0x64, 0x98, 0x12, 0x14, PartColor);
            }

            if ((int)MaximumWater % WaterPerDrop != 0)
            {
                Interface.DrawSprite(g, Interface.ItemPackSheet, 0x32 + DropSpacing * MaximumDrops, Y, 0x64, 0xAC, 0x18, 0x14, PartColor);
            }

            int WaterValue = (int)Water;
            int FullDrops = WaterValue / WaterPerDrop;
            Color DropColor = BrightSkyInterface.GetAlpha(DropAlpha * PartAlpha / BrightSkyInterface.FullIntensity);
            for (int D = 0; D < FullDrops; ++D)
            {
                Interface.DrawSprite(g, Interface.ItemPackSheet, 0x33 + DropSpacing * D, Y, 0, 0x48, 16, 20, DropColor);
            }

            int Remainder = WaterValue % WaterPerDrop;
            if (Remainder > 0)
            {
                int DropU = (3 - (int)(Remainder / 2.5f)) * 16;
                Interface.DrawSprite(g, Interface.ItemPackSheet, 0x33 + DropSpacing * FullDrops, Y, DropU, 0x48, 16, 20, DropColor);
            }
        }

        /// <summary>
        /// The three quick-use slots with their icon and count, and brackets around the one in use.
        /// </summary>
        private void DrawQuickSlots(CustomSpriteBatch g, ItemPack Pack, int SelectedQuickSlot)
        {
            for (int S = 0; S < ItemPack.QuickSlotCount; ++S)
            {
                QuickSlot ActiveSlot = Pack.ArrayQuickSlot[S];
                int SlotX = QuickSlotX + QuickSlotSpacing * S;
                Interface.DrawSprite(g, Interface.ItemPackSheet, SlotX, StatusY + 2, 0x24, 0x5C, 0x24, 0x24);

                if (ActiveSlot.IsEmpty)
                {
                    continue;
                }

                Interface.DrawItemIcon(g, ActiveSlot.Definition, SlotX + 2, StatusY + 4, 31, BrightSkyInterface.FullIntensity);
                if (ActiveSlot.Count > 1)
                {
                    if (ActiveSlot.Count >= 10)
                    {
                        Interface.DrawSprite(g, Interface.StayFrameSheet, 0x12F + QuickSlotSpacing * S, StatusY + 0x17, (ActiveSlot.Count / 10 % 10) * 12, 0xD4, 12, 12);
                    }

                    Interface.DrawSprite(g, Interface.StayFrameSheet, 0x13B + QuickSlotSpacing * S, StatusY + 0x17, (ActiveSlot.Count % 10) * 12, 0xD4, 12, 12);
                }
            }

            int Selection = SelectedQuickSlot + 1;
            int LeftX = Selection * QuickSlotSpacing + 0xFC;
            int RightX = Selection * QuickSlotSpacing + 0x113;
            Interface.DrawSprite(g, Interface.StayFrameSheet, LeftX, StatusY, 0x4A, 0x48, 16, 16);
            Interface.DrawSprite(g, Interface.StayFrameSheet, RightX, StatusY, 0x5A, 0x48, 16, 16);
            Interface.DrawSprite(g, Interface.StayFrameSheet, LeftX, StatusY + 0x16, 0x4A, 0x58, 16, 16);
            Interface.DrawSprite(g, Interface.StayFrameSheet, RightX, StatusY + 0x16, 0x5A, 0x58, 16, 16);
        }

        /// <summary>
        /// The floor plate at the top right, with the floor number, or the Boss label on the last floor.
        /// </summary>
        private void DrawFloorPlate(CustomSpriteBatch g, int FloorNumber, bool IsBossFloor)
        {
            Interface.DrawSprite(g, Interface.ItemPackSheet, FloorPlateX, StatusY, 0x9A, 1, 0x66, 0x29);

            if (IsBossFloor)
            {
                Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(0x23C, StatusY + 0x12, 0x26, 0x11), 0x78, 0x9E, 0x26, 0x12, Color.White);
                return;
            }

            if (FloorNumber < 10)
            {
                DrawFloorDigit(g, FloorNumber, 0x248);
                return;
            }

            DrawFloorDigit(g, FloorNumber / 10 % 10, 0x241);
            DrawFloorDigit(g, FloorNumber % 10, 0x24E);
        }

        private void DrawFloorDigit(CustomSpriteBatch g, int Digit, int X)
        {
            Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X, StatusY + 0x12, 14, 17), Digit * 12, 0x9E, 12, 18, Color.White);
        }

        /// <summary>
        /// The box at the bottom left holding the weapon's icon, under its label.
        /// </summary>
        private void DrawWeaponBox(CustomSpriteBatch g, OwnedWeapon Weapon, int BottomAlpha)
        {
            Color BoxColor = BrightSkyInterface.GetAlpha(BottomAlpha);
            Interface.DrawSprite(g, Interface.ItemPackSheet, 0x18, 0x1AC, 0x78, 0x37, 0x2A, 0x1D, BoxColor);
            Interface.DrawSprite(g, Interface.ItemPackSheet, 0x45, 0x1A8, 0xA2, 0x37, 0x2B, 0x10, BoxColor);
            Interface.DrawWeaponIcon(g, Weapon.Definition, 0x1D, 0x1A4, BrightSkyInterface.IconSize, BottomAlpha);
        }

        /// <summary>
        /// The attack gauge: the full row once it reaches 100 (flashing as it fills), otherwise the empty row and the rainbow fill.
        /// </summary>
        private void DrawAttackGauge(CustomSpriteBatch g, float Gauge, int BottomAlpha)
        {
            Color GaugeColor = BrightSkyInterface.GetAlpha(BottomAlpha);
            if (Gauge >= MaximumGauge)
            {
                int FullRowV = 0;
                if (AttackGaugeFlashTicksLeft > 0)
                {
                    FullRowV = 0x1C;
                }

                Interface.DrawSprite(g, Interface.AttackGaugeSheet, AttackGaugeX, AttackGaugeY, 0, FullRowV, 128, 28, GaugeColor);
                return;
            }

            Interface.DrawSprite(g, Interface.AttackGaugeSheet, AttackGaugeX, AttackGaugeY, 0, 0x54, 128, 28, GaugeColor);
            int FillWidth = Math.Max(0, Math.Min(99, (int)Gauge));
            Interface.DrawSprite(g, Interface.AttackGaugeSheet, 0x42, AttackGaugeY, 0x1A, 0x38, FillWidth, 28, GaugeColor);
        }

        /// <summary>
        /// One plate per ailment at the top, drawn goo first so that freeze ends on top. They slide with the HUD but do not shake (BtStatusErrDraw).
        /// </summary>
        private void DrawAilments(CustomSpriteBatch g, DungeonPlayer Player)
        {
            DrawAilmentPlate(g, Player, DungeonPlayer.Ailments.Goo, 0, 2);
            DrawAilmentPlate(g, Player, DungeonPlayer.Ailments.Curse, 1, 2);
            DrawAilmentPlate(g, Player, DungeonPlayer.Ailments.Poison, 1, 1);
            DrawAilmentPlate(g, Player, DungeonPlayer.Ailments.Stamina, 0, 1);
            DrawAilmentPlate(g, Player, DungeonPlayer.Ailments.Freeze, 1, 0);
        }

        private void DrawAilmentPlate(CustomSpriteBatch g, DungeonPlayer Player, DungeonPlayer.Ailments Ailment, int Column, int Row)
        {
            if (!Player.HasAilment(Ailment))
            {
                return;
            }

            Interface.DrawStretchedSprite(g, Interface.ItemPackSheet, new Rectangle(AilmentPlateX, SlideY - StatusOffsetY, 62, 35), 132 + Column * 62, 84 + Row * 36, 62, 36,
                Color.White);
        }
    }
}
