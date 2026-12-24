using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// MenuUseItemCheckFunc: what an item does to its target, a character (its life, its highest life, its defence), one of its weapons
    /// (repair, ABS, level) or the ridepod (fuel, repair). Asked without applying it tells whether the item would do anything; applied, it
    /// takes one of the item from its pile and names the system sound to play. The items that cure or bring a condition (poison, curse...)
    /// change the character's ActionCharacterStatus; a thirsty character eats nothing but the Plum Rice Ball.
    /// </summary>
    public static class DarkCloud2ItemUse
    {
        public enum Targets { Character, Weapon, Ridepod }

        /// <summary>
        /// The system sounds of the uses (SYSTEM_SE_RECOVER, SYSTEM_SE_PARAM_UP, the repair's 9).
        /// </summary>
        public const int SoundRecover = 0xA;
        public const int SoundRepair = 9;
        public const int SoundParameterUp = 0x1E;

        /// <summary>
        /// The battle bank's sound of a condition brought by an item (sndSePlay(se_battle_id, 0x56)).
        /// </summary>
        public const int SoundStatusBattle = 0x56;

        /// <summary>
        /// ConvertItemAttrToCharaAttr: the item's use bits that bring a condition and those that cure it, in the order of st_bittable.
        /// </summary>
        private static readonly int[] ArrayAddFlag = { 0x10000, 0x100000, 0x40000, 0x4000, 0x400000, 0x02000000, 0x08000000 };
        private const float NeededShare = 0.2f;
        private static readonly int[] ArrayCureFlag = { 0x20000, 0x200000, 0x80000, 0x8000, 0, 0x04000000, 0x10000000 };
        private static readonly int[] ArrayStatusBit =
        {
            ActionCharacterStatus.Poison, ActionCharacterStatus.Slow, ActionCharacterStatus.Curse, ActionCharacterStatus.Stop,
            ActionCharacterStatus.Power, ActionCharacterStatus.Stone, ActionCharacterStatus.Dry,
        };

        /// <summary>
        /// The Sound a use gives when it only brought a condition: the battle bank's 0x56 is to be played instead of a system sound.
        /// </summary>
        public const int SoundStatusRequest = -2;

        /// <summary>
        /// The Potato Pie and the Witch Parfait raise the defence by 4 up to 0x80; the Fruit of Eden the highest life by 8 up to 255.
        /// </summary>
        public const int DefenseStep = 4;
        public const int DefenseLimit = 0x80;
        public const int LifeStep = 8;
        public const int LifeLimit = 255;

        /// <summary>
        /// The ridepod fuel's energy (robo_data.AddPoint(150)) and a repair powder's points on a weapon (999: all of it).
        /// </summary>
        public const int FuelEnergy = 150;
        public const int RepairPoints = 999;

        /// <summary>
        /// Uses (or, with Apply false, tries) the item of Slot on Target: Member for a character or the ridepod, TargetWeapon (held by Member) for a
        /// weapon. Max and Monica are both given for the Double Pudding, AllyNumber for the weapon that rises. Returns how many effects the item had; Sound is the system sound of
        /// the use, -1 for none. A character healed counts against FloorTask, which also knows the floor's seal.
        /// </summary>
        public static int Use(PartyBagSlot Slot, DarkCloud2ItemTable ItemTable, Targets Target, ActionPartyMember Member, OwnedWeapon TargetWeapon,
            ActionPartyMember Max, ActionPartyMember Monica, bool Apply, int AllyNumber, Random LevelRandom, ActionFloorTask FloorTask, out int Sound)
        {
            Sound = -1;
            if (Slot == null || Slot.IsEmpty)
            {
                return 0;
            }

            DarkCloud2ItemInfo Info = ItemTable.GetInfo(Slot.ItemNumber);
            if (Info == null || !Info.HasUse)
            {
                return 0;
            }

            int Count = 0;
            int Used = 0;
            switch (Target)
            {
                case Targets.Character:
                    UseOnCharacter(Info, Member, Max, Monica, Apply, FloorTask, ref Count, ref Used, ref Sound);
                    break;

                case Targets.Weapon:
                    UseOnWeapon(Info, Member, TargetWeapon, Apply, AllyNumber, LevelRandom, ref Count, ref Used, ref Sound);
                    break;

                case Targets.Ridepod:
                    UseOnRidepod(Info, Member, Apply, FloorTask, ref Count, ref Used, ref Sound);
                    break;
            }

            if (Used != 0)
            {
                Slot.Remove(1);
            }

            if (Apply)
            {
                return Used;
            }

            return Count;
        }

        /// <summary>
        /// ITEM_USE_TARGET_CHARA: the defence foods, the Fruit of Eden, the Resurrection Powder on a fallen character, the Double Pudding on
        /// Max and Monica, then the life the item restores (value[0]); a fallen character eats nothing.
        /// </summary>
        private static void UseOnCharacter(DarkCloud2ItemInfo Info, ActionPartyMember Member, ActionPartyMember Max, ActionPartyMember Monica,
            bool Apply, ActionFloorTask FloorTask, ref int Count, ref int Used, ref int Sound)
        {
            if (Member == null || ((Info.TargetFlags & (DarkCloud2ItemInfo.TargetMax | DarkCloud2ItemInfo.TargetMonica)) == 0
                && (Info.TargetFlags & DarkCloud2ItemInfo.TargetMonster) == 0))
            {
                return;
            }

            bool IsDead = Member.HP <= 0;
            if (IsDead && (Info.ActionFlags & DarkCloud2ItemInfo.ActionEat) != 0)
            {
                return;
            }

            bool IsThirsty = Member.Status.Has(ActionCharacterStatus.Dry) && (Info.ActionFlags & DarkCloud2ItemInfo.ActionEat) != 0;
            int Number = Member.Character.Number;
            bool IsDefenseFood = (Info.ItemNumber == DarkCloud2ItemTable.ItemPotatoPie && Number == ActionCharacter.CharacterMax)
                || (Info.ItemNumber == DarkCloud2ItemTable.ItemWitchParfait && Number == ActionCharacter.CharacterMonica);
            if (IsDefenseFood && Member.Defense < DefenseLimit && !IsThirsty)
            {
                ++Count;
                if (Apply)
                {
                    Member.DefenseBonus = Math.Min(Member.DefenseBonus + DefenseStep, DefenseLimit - Member.Character.Defense);
                    Sound = SoundRecover;
                    ++Used;
                }
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemFruitOfEden && Member.MaximumHP < LifeLimit && !IsThirsty)
            {
                ++Count;
                if (Apply)
                {
                    ++Used;
                    Member.MaximumHPBonus = Math.Min(Member.MaximumHPBonus + LifeStep, LifeLimit - Member.Character.MaximumHP);
                    Sound = SoundRecover;
                }
            }

            // Under a white seal nothing heals.
            if (FloorTask.IsHealingSealed())
            {
                return;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemResurrectionPowder)
            {
                if (IsDead)
                {
                    ++Count;
                    if (Apply)
                    {
                        ++Used;
                        Member.HP = Member.MaximumHP;
                        Member.Status.Flags = 0;
                        FloorTask.Actions |= ActionFloorTask.ActionHeal;
                        Sound = SoundRecover;
                    }
                }

                return;
            }

            if (IsThirsty && Info.ItemNumber != DarkCloud2ItemTable.ItemPlumRiceBall)
            {
                return;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemDoublePudding)
            {
                bool IsMaxHurt = Max != null && Max.HP > 0 && Max.HP < Max.MaximumHP;
                bool IsMonicaHurt = Monica != null && Monica.HP > 0 && Monica.HP < Monica.MaximumHP;
                if (IsMaxHurt || IsMonicaHurt)
                {
                    ++Count;
                    if (Apply)
                    {
                        ++Used;
                        if (Max != null && Max.HP > 0)
                        {
                            Max.HP = Max.MaximumHP;
                        }

                        if (Monica != null && Monica.HP > 0)
                        {
                            Monica.HP = Monica.MaximumHP;
                        }

                        FloorTask.Actions |= ActionFloorTask.ActionHeal;
                        Sound = SoundRecover;
                    }
                }

                return;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemMellowBanana && (IsDead || Member.HP >= Member.MaximumHP))
            {
                return;
            }

            if ((Info.UseFlags & DarkCloud2ItemInfo.UseRestoreHP) != 0 && !IsDead && Member.HP < Member.MaximumHP)
            {
                ++Count;
                if (Apply)
                {
                    Member.HP = Math.Min(Member.HP + Info.ArrayValue[Used], Member.MaximumHP);
                    FloorTask.Actions |= ActionFloorTask.ActionHeal;
                    Sound = SoundRecover;
                    ++Used;
                }
            }

            UseOnStatus(Info, Member, Apply, FloorTask, ref Count, ref Used, ref Sound);
        }

        /// <summary>
        /// The conditions of MenuUseItemCheckFunc: each one the item brings that the character lacks, each one it cures that the character has.
        /// A change counts as one use; a cure sounds SYSTEM_SE_RECOVER, a condition brought alone the battle bank's 0x56.
        /// </summary>
        private static void UseOnStatus(DarkCloud2ItemInfo Info, ActionPartyMember Member, bool Apply, ActionFloorTask FloorTask, ref int Count,
            ref int Used, ref int Sound)
        {
            int Add = 0;
            int Cure = 0;
            for (int S = 0; S < ArrayStatusBit.Length; ++S)
            {
                if ((Info.UseFlags & ArrayAddFlag[S]) != 0)
                {
                    Add |= ArrayStatusBit[S];
                }

                if (ArrayCureFlag[S] != 0 && (Info.UseFlags & ArrayCureFlag[S]) != 0)
                {
                    Cure |= ArrayStatusBit[S];
                }
            }

            if (Add == 0 && Cure == 0)
            {
                return;
            }

            bool IsAvailable = false;
            bool IsChanged = false;
            bool IsCured = false;
            for (int S = 0; S < ArrayStatusBit.Length; ++S)
            {
                if (!Member.Status.Has(ArrayStatusBit[S]) && Add == ArrayStatusBit[S])
                {
                    IsAvailable = true;
                    if (Apply)
                    {
                        Member.Status.AddFromItem(Add);
                        IsChanged = true;
                    }
                }
            }

            for (int S = 0; S < ArrayStatusBit.Length; ++S)
            {
                if (Member.Status.Has(ArrayStatusBit[S]) && (Cure & ArrayStatusBit[S]) != 0)
                {
                    IsAvailable = true;
                    if (Apply)
                    {
                        IsCured = true;
                        IsChanged = true;
                        Member.Status.Clear(Cure);
                    }
                }
            }

            if (IsCured)
            {
                Sound = SoundRecover;
            }

            if (IsAvailable)
            {
                ++Count;
            }

            if (Apply && IsChanged)
            {
                if (Sound < 0)
                {
                    Sound = SoundStatusRequest;
                }

                FloorTask.Actions |= ActionFloorTask.ActionHeal;
                ++Used;
            }
        }

        /// <summary>
        /// ITEM_USE_TARGET_ITEM: the Level Up Powder, the ridepod fuel on the energy pack, a repair powder on the weapons it fits, the ABS filled.
        /// </summary>
        private static void UseOnWeapon(DarkCloud2ItemInfo Info, ActionPartyMember Member, OwnedWeapon TargetWeapon, bool Apply, int AllyNumber, Random LevelRandom,
            ref int Count, ref int Used, ref int Sound)
        {
            if (TargetWeapon == null || (Info.TargetFlags & DarkCloud2ItemInfo.TargetWeapon) == 0)
            {
                return;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemLevelUpPowder)
            {
                if (TargetWeapon.Definition.RidepodPart == Weapon.RidepodParts.None && !WeaponGrowth.IsLevelUp(TargetWeapon))
                {
                    ++Count;
                    if (Apply)
                    {
                        ++Used;
                        WeaponGrowth.LevelUp(TargetWeapon, AllyNumber, LevelRandom);
                        Sound = SoundParameterUp;
                    }
                }

                return;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemRidepodFuel)
            {
                if (TargetWeapon.Definition.RidepodPart == Weapon.RidepodParts.Pack && Member != null && Member.HP < Member.MaximumHP)
                {
                    ++Count;
                    if (Apply)
                    {
                        Member.HP = Math.Min(Member.HP + FuelEnergy, Member.MaximumHP);
                        Sound = SoundRepair;
                        ++Used;
                    }
                }

                return;
            }

            if ((Info.UseFlags & DarkCloud2ItemInfo.UseRepair) != 0 && WeaponGrowth.GetShownValue(TargetWeapon.WHP) < TargetWeapon.MaximumWHP
                && GetRepairItem(Member, TargetWeapon) == Info.ItemNumber)
            {
                ++Count;
                if (Apply)
                {
                    int Amount = RepairPoints;
                    if (TargetWeapon.Definition.RidepodPart == Weapon.RidepodParts.Arm)
                    {
                        Amount = TargetWeapon.MaximumWHP / 2;
                    }

                    TargetWeapon.WHP = Math.Min(TargetWeapon.WHP + Amount, TargetWeapon.MaximumWHP);
                    Sound = SoundRepair;
                    ++Used;
                }
            }

            if ((Info.UseFlags & DarkCloud2ItemInfo.UseFillAbs) != 0 && TargetWeapon.Abs < WeaponGrowth.GetAbsMaximum(TargetWeapon))
            {
                ++Count;
                if (Apply)
                {
                    Sound = SoundRecover;
                    TargetWeapon.Abs = WeaponGrowth.GetAbsMaximum(TargetWeapon);
                    ++Used;
                }
            }
        }

        /// <summary>
        /// ITEM_USE_TARGET_ROBO: the fuel fills 150 of the ridepod's energy, a repair powder all of its life (one gauge in the mod).
        /// </summary>
        private static void UseOnRidepod(DarkCloud2ItemInfo Info, ActionPartyMember Member, bool Apply, ActionFloorTask FloorTask, ref int Count, ref int Used,
            ref int Sound)
        {
            if (Member == null || (Info.TargetFlags & DarkCloud2ItemInfo.TargetRidepod) == 0 || FloorTask.IsHealingSealed())
            {
                return;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemRidepodFuel)
            {
                if (Member.HP < Member.MaximumHP)
                {
                    ++Count;
                    if (Apply)
                    {
                        Member.HP = Math.Min(Member.HP + FuelEnergy, Member.MaximumHP);
                        Sound = SoundRepair;
                        ++Used;
                    }
                }
            }
            else if ((Info.UseFlags & DarkCloud2ItemInfo.UseRepair) != 0 && Member.HP < Member.MaximumHP)
            {
                ++Count;
                if (Apply)
                {
                    Sound = SoundRecover;
                    Member.HP = Member.MaximumHP;
                    ++Used;
                }
            }
        }

        /// <summary>
        /// GetEnableRepairItemNo: the melee weapons and the ridepod's arms take the repair powder, Max's guns the gun repair powder, Monica's
        /// armlets the magic repair powder, the energy packs the fuel.
        /// </summary>
        public static int GetRepairItem(ActionPartyMember Member, OwnedWeapon TargetWeapon)
        {
            if (TargetWeapon.Definition.RidepodPart == Weapon.RidepodParts.Arm)
            {
                return DarkCloud2ItemTable.ItemMeleeRepair;
            }

            if (TargetWeapon.Definition.RidepodPart == Weapon.RidepodParts.Pack)
            {
                return DarkCloud2ItemTable.ItemRidepodFuel;
            }

            if (TargetWeapon.Definition.RidepodPart != Weapon.RidepodParts.None || Member == null)
            {
                return 0;
            }

            if (!Member.IsSubWeaponFile(TargetWeapon.Definition.RelativePath))
            {
                return DarkCloud2ItemTable.ItemMeleeRepair;
            }

            if (Member.Character.Number == ActionCharacter.CharacterMonica)
            {
                return DarkCloud2ItemTable.ItemMagicRepair;
            }

            return DarkCloud2ItemTable.ItemGunRepair;
        }

        /// <summary>
        /// NowUseNeedItemCheck: an item the member needs now, with under a fifth of its life or of a weapon's WHP left, or an ailment the item cures. The
        /// Fruit of Eden and the Potato Pie are always wanted, and the Witch Parfait once Monica is there.
        /// </summary>
        public static bool IsNeeded(DarkCloud2ItemInfo Info, ActionPartyMember Member, int Life, bool HasMonica)
        {
            if (Info.ItemNumber == DarkCloud2ItemTable.ItemFruitOfEden || Info.ItemNumber == DarkCloud2ItemTable.ItemPotatoPie)
            {
                return true;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemWitchParfait)
            {
                return HasMonica;
            }

            if (Member.Character.Number == ActionCharacter.CharacterRidepod)
            {
                return IsRepairNeeded(Info, Member, Member.HeldMainWeapon);
            }

            if ((Info.UseFlags & DarkCloud2ItemInfo.UseRestoreHP) != 0 && Life < Member.MaximumHP * NeededShare)
            {
                return true;
            }

            for (int S = 0; S < ArrayCureFlag.Length; ++S)
            {
                if ((Info.UseFlags & ArrayCureFlag[S]) != 0 && Member.Status.Has(ArrayStatusBit[S]))
                {
                    return true;
                }
            }

            return IsRepairNeeded(Info, Member, Member.HeldMainWeapon) || IsRepairNeeded(Info, Member, Member.HeldSubWeapon);
        }

        /// <summary>
        /// The same for the ridepod's fuel, whoever's page is open.
        /// </summary>
        public static bool IsFuelNeeded(ActionPartyMember Ridepod, int Life)
        {
            return Life < Ridepod.MaximumHP * NeededShare;
        }

        private static bool IsRepairNeeded(DarkCloud2ItemInfo Info, ActionPartyMember Member, OwnedWeapon HeldWeapon)
        {
            return HeldWeapon != null && HeldWeapon.WHP < HeldWeapon.MaximumWHP * NeededShare && GetRepairItem(Member, HeldWeapon) == Info.ItemNumber;
        }
    }
}
