using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the weapon page writes around a weapon of its row (BtlWeaponDraw): its WHP and ABS, its values, its abilities, its sockets, the plate of
    /// its name, the empty place, and the powders the party holds.
    /// </summary>
    public class WeaponStatusBoard
    {
        private const int PlateWidth = 0xAC;
        private const int PlateHeight = 0x34;
        private const int PlateU = 0xD4;
        private const int DigitU = 0xD4;
        private const int DigitV = 500;
        private const int DigitWidth = 12;
        private const int DigitHeight = 13;
        private const int SlashU = DigitU + 0x78;
        private const int GaugeHeight = 8;
        private const int AbsGaugeWidth = 99;
        private const int StatStep = 16;
        private const int StatU = 0x110;
        private const int StatV = 0xCC;

        private const int AbilityCount = 13;
        private const int AbilityColumnCount = 5;
        private const int AbilityWidth = 0x14;
        private const int AbilityHeight = 0x15;
        private const int LastFirstColumnAbility = 7;
        private const int FragileBit = 8;
        private const int DurableBit = 9;
        private const int AbilityPlateStep = 0x18;
        private const int AbilityPlateMiddleWidth = 100;
        private const int GoodPlateV = 0x80;
        private const int BadPlateV = 0x68;

        private const int SocketSize = 0x2A;
        private const int SocketShadowAlpha = 80;

        private const int EmptyCornerSize = 0x12;
        private const int EmptyPlateU = 0xD4;
        private const int EmptyPlateV = 0x159;

        private const int PowderIconX = 0x10;
        private const int PowderStep = 0x22;
        private const int PowderNamesMessage = 423;

        private readonly BrightSkyInterface Interface;
        private readonly MenuMessages Messages;

        public WeaponStatusBoard(BrightSkyInterface Interface, MenuMessages Messages)
        {
            this.Interface = Interface;
            this.Messages = Messages;
        }

        /// <summary>
        /// DrawWepStatus and DrawWepDamageDraw: the plate, lit for the weapon held, with the WHP and the ABS over their maximums.
        /// </summary>
        public void DrawStatus(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, bool IsEquipped, int Alpha)
        {
            Color PlateColor = BrightSkyInterface.GetAlpha(Alpha);
            int PlateV = 0;
            if (IsEquipped)
            {
                PlateV = PlateHeight;
            }

            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(X, Y + 1, PlateWidth, PlateHeight - 1), PlateU, PlateV, PlateWidth, PlateHeight, PlateColor);

            int GaugeX = X + 0x3E;
            int GaugeY = Y + 0xF;
            int WHP = Math.Max(0, (int)Math.Ceiling(ShownWeapon.WHP));
            Interface.FillBox(g, GaugeX, GaugeY - 1, ShownWeapon.MaximumWHP + 1, GaugeHeight + 2, BrightSkyInterface.GetPlainColor(0x4F, 0x4F, 0x4F, Alpha));
            Interface.DrawGradient(g, GaugeX, GaugeY, WHP, GaugeHeight, BrightSkyInterface.GetPlainColor(0xFF, 0x80, 0x00, Alpha), BrightSkyInterface.GetPlainColor(0xFF, 0x20, 0x00, Alpha));
            DrawValueAndMaximum(g, WHP, ShownWeapon.MaximumWHP, GaugeX + 0x10, GaugeX + 0x30, GaugeY - 7, PlateColor);

            GaugeY += 0x14;
            int AbsMaximum = Math.Max(1, ShownWeapon.AbsForNextLevel);
            int Abs = Math.Min(AbsMaximum, (int)ShownWeapon.Abs);
            int DigitCount = AbsMaximum.ToString().Length;
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(GaugeX, GaugeY, Abs * AbsGaugeWidth / AbsMaximum, GaugeHeight), 0x100, 0x78, 8, 8,
                PlateColor);
            DrawValueAndMaximum(g, Abs, AbsMaximum, GaugeX + DigitCount * 8, GaugeX + DigitCount * 0x18, GaugeY - 7, PlateColor);
        }

        private void DrawValueAndMaximum(CustomSpriteBatch g, int Value, int Maximum, int SlashX, int MaximumRightX, int Y, Color DigitColor)
        {
            Interface.DrawMenuNumber(g, Interface.WeaponStatusSheet, Maximum, MaximumRightX, Y, DigitU, DigitV, DigitWidth, DigitHeight, DigitColor);
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, SlashX, Y, SlashU, DigitV, DigitWidth, DigitHeight - 1, DigitColor);
            Interface.DrawMenuNumber(g, Interface.WeaponStatusSheet, Value, SlashX, Y, DigitU, DigitV, DigitWidth, DigitHeight, DigitColor);
        }

        /// <summary>
        /// DrawWepVolumeDisplay: the element the weapon strikes with, then its attack, endurance, speed and magic with what is set in it.
        /// FaceSheet is the sheet of the characters' faces, which holds the elements' and abilities' small pictures.
        /// </summary>
        public void DrawValues(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, Texture2D FaceSheet, int Alpha)
        {
            Color ValueColor = BrightSkyInterface.GetAlpha(Alpha);
            if (ShownWeapon.Element != OwnedWeapon.NoElement && FaceSheet != null)
            {
                Interface.DrawSprite(g, FaceSheet, X, Y - 0x10, 0xE0, ShownWeapon.Element * 0x10, 0x20, 0x10, ValueColor);
            }

            int[] ArrayValue = new int[]
            {
                Math.Min(ShownWeapon.GetTotalAttack(), ShownWeapon.Definition.AttackMaximum),
                Math.Min(ShownWeapon.GetTotalEndurance(), OwnedWeapon.MaximumStat),
                Math.Min(ShownWeapon.GetTotalSpeed(), OwnedWeapon.MaximumStat),
                Math.Min(ShownWeapon.GetTotalMagic(), ShownWeapon.Definition.MagicMaximum),
            };

            for (int V = 0; V < ArrayValue.Length; ++V)
            {
                Interface.DrawSprite(g, Interface.WeaponStatusSheet, X, Y + V * StatStep, StatU, StatV + V * StatStep, StatStep, StatStep, ValueColor);
                Interface.DrawNumber(g, Interface.WeaponStatusSheet, ArrayValue[V], X + StatStep + DigitWidth * 3 - 2, Y + V * StatStep + 2, DigitU, DigitV, DigitWidth,
                    DigitHeight, 1, ValueColor);
            }
        }

        /// <summary>
        /// DrawWeaponNameBoard.
        /// </summary>
        public void DrawNameBoard(CustomSpriteBatch g, int X, int Y, int Brightness, int Alpha)
        {
            Color BoardColor = BrightSkyInterface.GetColor(Brightness, Brightness, Brightness, Alpha);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(X, Y + 1, 0x28, 0x1F), 0xE0, 0x1A8, 0x28, 0x20, BoardColor);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(X + 0x28, Y + 1, 0x99, 0x1F), 0x108, 0x1A8, 0x78, 0x20, BoardColor);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(X + 0xAC, Y + 1, 0x20, 0x1F), 0xD4, 0x1D4, 0x20, 0x20, BoardColor);
        }

        private static bool HasAbility(OwnedWeapon ShownWeapon, int Bit)
        {
            return ((int)ShownWeapon.GetTotalAbilities() & (1 << Bit)) != 0;
        }

        /// <summary>
        /// Each ability's small picture: 1 to 7 down one column of the sheet, the others down the one beside it, Fragile's and Durable's exchanged.
        /// </summary>
        private void DrawAbilityIcon(CustomSpriteBatch g, Texture2D FaceSheet, int Bit, int X, int Y, Color IconColor)
        {
            int IconU = 0xEC;
            int IconRow = Bit;
            if (Bit > LastFirstColumnAbility)
            {
                IconU = 0xD8;
                IconRow = Bit - LastFirstColumnAbility;
                if (Bit == FragileBit)
                {
                    IconRow = 2;
                }
                else if (Bit == DurableBit)
                {
                    IconRow = 1;
                }
            }

            Interface.DrawStretchedSprite(g, FaceSheet, new Rectangle(X, Y, AbilityWidth, AbilityHeight), IconU, 0x14 * (IconRow - 1) + 0x50, AbilityWidth, AbilityWidth, IconColor);
        }

        /// <summary>
        /// WeaponOptionStatusDraw: the pictures of the weapon's abilities, five to a line.
        /// </summary>
        public void DrawAbilityIcons(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, Texture2D FaceSheet, int Alpha)
        {
            if (FaceSheet == null)
            {
                return;
            }

            int IconCount = 0;
            for (int A = 1; A <= AbilityCount; ++A)
            {
                if (HasAbility(ShownWeapon, A))
                {
                    DrawAbilityIcon(g, FaceSheet, A, X + IconCount % AbilityColumnCount * AbilityWidth, Y + IconCount / AbilityColumnCount * AbilityWidth,
                        BrightSkyInterface.GetAlpha(Alpha));
                    ++IconCount;
                }
            }
        }

        private static bool IsBadAbility(int Bit)
        {
            Weapon.WeaponAbilities Ability = (Weapon.WeaponAbilities)(1 << Bit);
            return Ability == Weapon.WeaponAbilities.Poor || Ability == Weapon.WeaponAbilities.Thirst || Ability == Weapon.WeaponAbilities.Fragile;
        }

        /// <summary>
        /// Draw1: beside the weapon whose buttons are open, a plate for each of its abilities, the harmful ones on another colour. Nothing without
        /// an ability.
        /// </summary>
        public void DrawAbilityPlates(CustomSpriteBatch g, int X, int Y, OwnedWeapon ShownWeapon, Texture2D FaceSheet, int Alpha)
        {
            List<int> ListBit = new List<int>();
            for (int A = 1; A <= AbilityCount; ++A)
            {
                if (HasAbility(ShownWeapon, A))
                {
                    ListBit.Add(A);
                }
            }

            if (ListBit.Count == 0)
            {
                return;
            }

            Color PlateColor = BrightSkyInterface.GetAlpha(Alpha);
            int RowY = Y - ListBit.Count * 10;
            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(X + 0x1E, RowY - 0x17, 0x52, 0x17), 0x80, 0x68, 0x52, 0x18, PlateColor);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, X - 0x24, Y - 10, 0x80, 0x80, 0x20, 0x20, PlateColor);
            foreach (int Bit in ListBit)
            {
                int PlateV = GoodPlateV;
                if (IsBadAbility(Bit))
                {
                    PlateV = BadPlateV;
                }

                Interface.DrawSprite(g, Interface.PersonalBoardSheet, X, RowY, 0x20, PlateV, 0x20, AbilityPlateStep, PlateColor);
                Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(X + 0x20, RowY, AbilityPlateMiddleWidth, AbilityPlateStep), 0x40, PlateV, 0x14,
                    AbilityPlateStep, PlateColor);
                Interface.DrawSprite(g, Interface.PersonalBoardSheet, X + 0x84, RowY, 0x78, PlateV, 8, AbilityPlateStep, PlateColor);
                if (FaceSheet != null)
                {
                    DrawAbilityIcon(g, FaceSheet, Bit, X + 2, RowY + 2, PlateColor);
                }

                string AbilityName = Messages.GetAbilityName(Bit);
                int NameWidth = Interface.Font.MeasureWidth(AbilityName, GaijiFont.MenuStyle);
                Interface.DrawText(g, AbilityName, X + 0x52 - NameWidth / 2, RowY + 2, GaijiFont.MenuStyle, Alpha);
                RowY += AbilityPlateStep;
            }
        }

        public static int GetSocketCount(Weapon ShownWeapon)
        {
            int SocketCount = 0;
            foreach (Weapon.SlotKinds ActiveSlot in ShownWeapon.GetSlots())
            {
                if (ActiveSlot != Weapon.SlotKinds.None)
                {
                    ++SocketCount;
                }
            }

            return SocketCount;
        }

        /// <summary>
        /// DrawWepHole and DrawWepAttach, centred on CentreX: the weapon's sockets with what is set in them, a synthesis socket blue, or yellow once
        /// filled.
        /// </summary>
        public void DrawSockets(CustomSpriteBatch g, int CentreX, int Y, OwnedWeapon ShownWeapon, int Alpha)
        {
            Weapon.SlotKinds[] ArraySlot = ShownWeapon.Definition.GetSlots();
            Attachment[] ArraySocketAttachment = ShownWeapon.GetSocketAttachments();
            int SocketCount = GetSocketCount(ShownWeapon.Definition);
            int FirstX = CentreX - SocketCount * 0x12;
            for (int S = 0; S < SocketCount; ++S)
            {
                int SocketX = FirstX + S * SocketSize;
                int SocketV = 0xE0;
                Color SocketColor = BrightSkyInterface.GetAlpha(Alpha);
                if (ArraySlot[S] == Weapon.SlotKinds.Synthesis)
                {
                    SocketColor = BrightSkyInterface.GetColor(0x28, 0x28, 0xA0, Alpha);
                }

                if (ArraySocketAttachment[S] != null)
                {
                    SocketV += SocketSize;
                    if (ArraySlot[S] == Weapon.SlotKinds.Synthesis)
                    {
                        SocketColor = BrightSkyInterface.GetColor(0xFF, 0xE8, 0x02, Alpha);
                    }
                }

                Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(SocketX + 1, Y + 2, SocketSize, SocketSize - 1), 0xD4, SocketV, SocketSize, SocketSize,
                    BrightSkyInterface.GetColor(0, 0, 0, SocketShadowAlpha * Alpha / BrightSkyInterface.FullIntensity));
                Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(SocketX, Y + 1, SocketSize, SocketSize - 1), 0xD4, SocketV, SocketSize, SocketSize,
                    SocketColor);
                if (ArraySocketAttachment[S] != null)
                {
                    Interface.DrawAttachmentIcon(g, ArraySocketAttachment[S], SocketX + 4, Y + 6, BrightSkyInterface.IconSize, Alpha);
                }
            }
        }

        /// <summary>
        /// DrawMenuNothing: the dashed frame of a place without a weapon, with its plate in the middle.
        /// </summary>
        public void DrawEmptyPlace(CustomSpriteBatch g, int X, int Y, int Width, int Height, int Alpha)
        {
            Color FrameColor = BrightSkyInterface.GetAlpha(Alpha);
            int InnerWidth = Width - EmptyCornerSize * 2;
            int InnerHeight = Height - EmptyCornerSize * 2;
            int RightX = X + EmptyCornerSize + InnerWidth;
            int BottomY = Y + EmptyCornerSize + InnerHeight;
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, X, Y, EmptyPlateU, EmptyPlateV, EmptyCornerSize, EmptyCornerSize, FrameColor);
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, RightX, Y, EmptyPlateU + EmptyCornerSize, EmptyPlateV, EmptyCornerSize, EmptyCornerSize, FrameColor);
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, X, BottomY, EmptyPlateU, EmptyPlateV + EmptyCornerSize, EmptyCornerSize, EmptyCornerSize, FrameColor);
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, RightX, BottomY, EmptyPlateU + EmptyCornerSize, EmptyPlateV + EmptyCornerSize, EmptyCornerSize, EmptyCornerSize,
                FrameColor);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(X + EmptyCornerSize, Y, InnerWidth, EmptyCornerSize), EmptyPlateU + 0x10, EmptyPlateV, 4,
                EmptyCornerSize, FrameColor);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(X + EmptyCornerSize, BottomY, InnerWidth, EmptyCornerSize), EmptyPlateU + 0x10,
                EmptyPlateV + EmptyCornerSize, 4, EmptyCornerSize, FrameColor);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(X, Y + EmptyCornerSize, EmptyCornerSize, InnerHeight), EmptyPlateU, EmptyPlateV + 0xE,
                EmptyCornerSize, 4, FrameColor);
            Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(RightX, Y + EmptyCornerSize, EmptyCornerSize, InnerHeight), EmptyPlateU + EmptyCornerSize,
                EmptyPlateV + 0xE, EmptyCornerSize, 4, FrameColor);
            Interface.DrawSprite(g, Interface.WeaponStatusSheet, X - 0x33 + InnerWidth / 2, Y - 1 + InnerHeight / 2, 0xFA, 0x1D2, 0x86, 0x22, FrameColor);
        }

        /// <summary>
        /// RepairAndLevelUpDraw: how many Repair Powders and Powerup Powders the party holds, each under its picture. A null powder is left out.
        /// </summary>
        public void DrawPowders(CustomSpriteBatch g, int X, int Y, ItemPack Pack, Item RepairPowder, Item PowerUpPowder, int Alpha)
        {
            Interface.DrawHelpWindow(g, X - 10, Y, 10.7f, 2.2f, Alpha);
            Item[] ArrayPowder = new Item[] { RepairPowder, PowerUpPowder };
            for (int P = 0; P < ArrayPowder.Length; ++P)
            {
                int RowY = Y + 0xE + P * PowderStep;
                int Count = 0;
                if (ArrayPowder[P] != null)
                {
                    Count = Pack.CountItem(ArrayPowder[P]);
                    Interface.DrawItemIcon(g, ArrayPowder[P], X + PowderIconX, RowY, BrightSkyInterface.IconSize, Alpha);
                }

                Interface.DrawSprite(g, Interface.BattleStatusSheet, X + 0x9A, RowY + 8, 0x60, 0x58, 0x10, 0x10, BrightSkyInterface.GetAlpha(Alpha));
                int CountX = X + 0xC0;
                if (Count >= 10)
                {
                    CountX += 6;
                }

                Interface.DrawNumber(g, Interface.StayFrameSheet, Count, CountX, RowY + 8, 0, 158, 12, 18, 2, BrightSkyInterface.GetAlpha(Alpha));
            }

            int[] ArrayLineX = new int[] { X + 0x36, X + 0x4A, X + 0x36, X + 0x4A };
            int[] ArrayLineY = new int[] { Y + 0xC, Y + 0x1C, Y + 0x2E, Y + 0x3E };
            List<string> ListLine = Messages.GetLines(PowderNamesMessage);
            for (int L = 0; L < ListLine.Count && L < ArrayLineX.Length; ++L)
            {
                Interface.DrawText(g, ListLine[L], ArrayLineX[L], ArrayLineY[L], GaijiFont.MenuStyle, Alpha);
            }
        }
    }
}
