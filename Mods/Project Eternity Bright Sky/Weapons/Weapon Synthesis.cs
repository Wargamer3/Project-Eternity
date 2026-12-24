using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How the weapons of Dark Cloud 2 are improved: any item Spectrumized into an attachment (CGameDataUsed::ToSpectolTrans), the attachments
    /// fused with a weapon for its synth points (WeaponFusion), and a weapon strong enough built up into another (IsBuildUp,
    /// BuildUpWeaponTrans).
    /// </summary>
    public static class WeaponSynthesis
    {
        /// <summary>
        /// The most of a pile Spectrumized at once.
        /// </summary>
        public const int SpectrumizeLimit = 100;

        /// <summary>
        /// A weapon Spectrumized under this level leaves one random value and its spectrum value is random, 1 to 4 each.
        /// </summary>
        private const int StrongLevel = 5;
        private const int LowRange = 4;
        private const int StrongValueLimit = 20;
        private const float StrongShare = 0.6f;

        /// <summary>
        /// A fish leaves 2 of the last element, Scale.
        /// </summary>
        private const int FishStatus = 9;
        private const int FishPoints = 2;

        /// <summary>
        /// IsBuildUp: a weapon reaches a build up from nine tenths of its attack and elements, and gains a tenth of them (BuildUpWeaponTrans).
        /// </summary>
        private const float BuildUpNeededShare = 0.9f;
        private const float BuildUpGainedShare = 0.1f;

        /// <summary>
        /// etcitem_spectol_table: which value each item raises, from item 1 (0 to 7 the elements, 10 the attack, 11 the durability)...
        /// </summary>
        private static readonly int[] ArrayItemSlot =
        {
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 11, 11, 11, 0, 11, 11, 6, 3, 2, 6, 11, 5, 2, 1, 5,
            1, 11, 11, 10, 4, 3, 0, 2, 4, 0, 1, 1, 4, 11, 10, 4, 5, 1, 1, 4, 0, 4, 10, 10, 2,
            3, 5, 0, 0, 4, 4, 1, 4, 3, 3, 6, 3, 11, 1, 0, 0, 0, 3, 4, 4, 1, 1, 1, 3, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 4, 4, 4, 3, 6, 0, 1, 5, 11, 5, 0, 0, 2, 3, 2, 2,
            2, 2, 5, 5, 4, 1, 1, 2, 3, 0, 11, 1, 1, 1, 1, 1, 1, 1, 1, 6, 1, 1, 1, 1, 1,
            1, 1, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 0, 6, 6, 1, 0, 11, 10, 7,
            5, 1, 7, 11, 0, 4, 0, 1, 2, 3, 5, 7, 4, 6, 0, 10, 11, 5, 11, 10, 11, 6, 11, 11, 11,
            3, 1, 1, 1, 1, 1, 0, 1, 1, 7, 1, 6, 6, 7, 4, 0, 6, 6, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            2, 7, 7, 7, 7, 0, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 4, 4, 4, 0, 0, 0, 4, 4, 4,
            10, 10, 10, 10, 10, 10, 2, 2, 2, 3, 3, 3, 5, 5, 5, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
        };

        /// <summary>
        /// ...by 2 for one, but 1 for the items of these ranges (first and last), and for three others 0, 1 and 3.
        /// </summary>
        private const int ItemSlotAttack = 10;
        private const int ItemPoints = 2;
        private static readonly int[] ArraySinglePointRange =
        {
            1, 110, 143, 144, 164, 164, 171, 173, 175, 209, 237, 244, 246, 252, 274, 274, 295, 295, 302, 306, 308, 309, 311, 311, 337, 375, 382, 389,
            422, 424,
        };
        private const int ItemWithoutPoints = 291;
        private const int ItemWithThreePoints = 391;

        /// <summary>
        /// CheckWeaponAttribute's pairs: a bit of the weapon and the bit of the part that cancel each other.
        /// </summary>
        private const int SpecialCount = 12;
        private static readonly int[] ArrayOppositeSpecial = { 0x2, 0x1, 0, 0, 0, 0x40, 0x20, 0x100, 0x80, 0x400, 0x200, 0 };

        /// <summary>
        /// GetStatusParam: the ten values of a weapon.
        /// </summary>
        public static int[] GetStatus(OwnedWeapon Source)
        {
            int[] ArrayStatus = new int[DarkCloud2Attachment.StatusCount];
            ArrayStatus[DarkCloud2Attachment.StatusAttack] = Source.Attack;
            ArrayStatus[DarkCloud2Attachment.StatusEndurance] = Source.Endurance;
            Source.ArrayElement.CopyTo(ArrayStatus, DarkCloud2Attachment.StatusFirstElement);
            return ArrayStatus;
        }

        public static void SetStatus(OwnedWeapon Target, int[] ArrayStatus)
        {
            Target.Attack = ArrayStatus[DarkCloud2Attachment.StatusAttack];
            Target.Endurance = ArrayStatus[DarkCloud2Attachment.StatusEndurance];
            Array.Copy(ArrayStatus, DarkCloud2Attachment.StatusFirstElement, Target.ArrayElement, 0, Target.ArrayElement.Length);
        }

        /// <summary>
        /// CheckParamLimmit: the ten values within the highest of the weapon's file (0 for a weapon without any).
        /// </summary>
        public static void CheckLimits(Weapon Definition, int[] ArrayStatus)
        {
            if (Definition.AttackMaximum > 0)
            {
                ArrayStatus[DarkCloud2Attachment.StatusAttack] = Math.Min(ArrayStatus[DarkCloud2Attachment.StatusAttack], Definition.AttackMaximum);
            }

            if (Definition.EnduranceMaximum > 0)
            {
                ArrayStatus[DarkCloud2Attachment.StatusEndurance] = Math.Min(ArrayStatus[DarkCloud2Attachment.StatusEndurance], Definition.EnduranceMaximum);
            }

            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                int Status = DarkCloud2Attachment.StatusFirstElement + E;
                ArrayStatus[Status] = Math.Max(0, Math.Min(ArrayStatus[Status], Definition.ArrayElementMaximum[E]));
            }
        }

        /// <summary>
        /// CheckWeaponAttribute: the bits of both, without the pairs that cancel each other.
        /// </summary>
        public static int JoinSpecials(int WeaponSpecial, int PartSpecial)
        {
            for (int S = 0; S < SpecialCount; ++S)
            {
                int Bit = 1 << S;
                int Opposite = ArrayOppositeSpecial[S];
                if (Opposite != 0 && (WeaponSpecial & Bit) != 0 && (PartSpecial & Opposite) != 0)
                {
                    WeaponSpecial &= ~Bit;
                    PartSpecial &= ~Opposite;
                }
            }

            return WeaponSpecial | PartSpecial;
        }

        /// <summary>
        /// SetItemSpectolPoint: Count of the item raise one value.
        /// </summary>
        private static void AddItemPoints(int ItemNumber, int Count, DarkCloud2Attachment Result)
        {
            if (ItemNumber <= 0 || ItemNumber > ArrayItemSlot.Length)
            {
                return;
            }

            int Points = ItemPoints;
            for (int R = 0; R < ArraySinglePointRange.Length; R += 2)
            {
                if (ItemNumber >= ArraySinglePointRange[R] && ItemNumber <= ArraySinglePointRange[R + 1])
                {
                    Points = 1;
                }
            }

            if (ItemNumber == ItemWithoutPoints)
            {
                Points = 0;
            }
            else if (ItemNumber == ItemWithThreePoints)
            {
                Points = 3;
            }

            int Slot = ArrayItemSlot[ItemNumber - 1];
            int Status = DarkCloud2Attachment.StatusFirstElement + Slot;
            if (Slot >= ItemSlotAttack)
            {
                Status = Slot - ItemSlotAttack;
            }

            Result.ArrayStatus[Status] = Points * Count;
        }

        /// <summary>
        /// ToSpectolTrans for Count of a bag pile: an attachment gives its own values, a fish some Scale, anything else its item's points.
        /// </summary>
        public static DarkCloud2Attachment SpectrumizeItem(PartyBagSlot Slot, int Count, DarkCloud2ItemTable ItemTable)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(Slot.ItemNumber);
            DarkCloud2Attachment Result = new DarkCloud2Attachment();
            Result.SourceItem = Slot.ItemNumber;
            Result.Name = ItemTable.GetName(Slot.ItemNumber);
            Result.SpectrumType = DarkCloud2Attachment.SpectrumTypes.Item;
            Result.SpectrumValue = Count;
            if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.Attachment)
            {
                DarkCloud2Attachment Source = ItemTable.GetAttachment(Slot);
                for (int S = 0; S < DarkCloud2Attachment.StatusCount; ++S)
                {
                    Result.ArrayStatus[S] = Source.ArrayStatus[S] * Count;
                }

                Result.Special = Source.Special;
                Result.SpectrumType = DarkCloud2Attachment.SpectrumTypes.Attachment;
                if (Slot.ItemNumber == DarkCloud2ItemTable.ItemMonsterDrop)
                {
                    Result.SpectrumValue = Source.SpectrumValue;
                }
            }
            else if (Info.Type == DarkCloud2ItemInfo.TypeFish)
            {
                Result.ArrayStatus[FishStatus] = FishPoints;
                Result.SpectrumValue = 1;
                if (Slot.Fish.Name.Length > 0)
                {
                    Result.Name = Slot.Fish.Name;
                }
            }
            else
            {
                AddItemPoints(Slot.ItemNumber, Count, Result);
            }

            Result.CheckLimits();
            return Result;
        }

        /// <summary>
        /// ToSpectolTrans for a weapon, or a part of the ridepod, which counts as an item: from level 5 the weapon leaves its attack, six tenths
        /// of its other values, its special bits and a spectrum value of its level, up to 20.
        /// </summary>
        public static DarkCloud2Attachment SpectrumizeWeapon(OwnedWeapon Source, DarkCloud2ItemInfo Info, Random SpectrumRandom)
        {
            DarkCloud2Attachment Result = new DarkCloud2Attachment();
            Result.SourceItem = Info.ItemNumber;
            Result.Name = Source.Name;
            if (Source.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                Result.SpectrumType = DarkCloud2Attachment.SpectrumTypes.Item;
                Result.SpectrumValue = 1;
                AddItemPoints(Info.ItemNumber, 1, Result);
                return Result;
            }

            Result.Level = Source.Level;
            if (Source.Level < StrongLevel)
            {
                Result.SpectrumType = DarkCloud2Attachment.SpectrumTypes.LowWeapon;
                Result.SpectrumValue = SpectrumRandom.Next(LowRange) + 1;
                int Points = SpectrumRandom.Next(LowRange) + 1;
                Result.ArrayStatus[SpectrumRandom.Next(DarkCloud2Attachment.StatusCount)] = Points;
                return Result;
            }

            Result.SpectrumType = DarkCloud2Attachment.SpectrumTypes.Weapon;
            Result.SpectrumValue = Math.Min(Source.Level, StrongValueLimit);
            Result.Special = Source.Special;
            GetStatus(Source).CopyTo(Result.ArrayStatus, 0);
            for (int S = DarkCloud2Attachment.StatusEndurance; S < DarkCloud2Attachment.StatusCount; ++S)
            {
                Result.ArrayStatus[S] = (int)(StrongShare * Result.ArrayStatus[S]);
            }

            Result.CheckLimits();
            return Result;
        }

        /// <summary>
        /// What of the attack (0) or an element (1 to 8) is still under nine tenths of the target's.
        /// </summary>
        public static bool IsStatusLacking(OwnedWeapon Source, Weapon Target, int Status)
        {
            if (Status == 0)
            {
                return Source.Attack < Target.Attack * BuildUpNeededShare;
            }

            return Source.ArrayElement[Status - 1] < Target.ArrayElement[Status - 1] * BuildUpNeededShare;
        }

        /// <summary>
        /// IsBuildUp for one target: every value high enough.
        /// </summary>
        public static bool IsBuildUpReached(OwnedWeapon Source, Weapon Target)
        {
            for (int S = 0; S <= ActionHit.ElementCount; ++S)
            {
                if (IsStatusLacking(Source, Target, S))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// CheckBuildUpMonsterCondition: each of the target's monsters was beaten once.
        /// </summary>
        public static bool AreMonstersBeaten(Weapon Target, MonsterKillCounts KillCounts)
        {
            foreach (int ActiveMonster in Target.ArrayBuildUpMonster)
            {
                if (ActiveMonster != Weapon.NoBuildUpMonster && KillCounts.GetCount(ActiveMonster) <= 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// BuildUpWeaponTrans: the weapon becomes Target at level 0 with the same share of ABS, gains a tenth of the target's attack and elements
        /// and its special bits, and keeps its WHP, its durability and its synth points.
        /// </summary>
        public static void BuildUp(OwnedWeapon Source, Weapon Target)
        {
            float AbsMaximum = WeaponGrowth.GetAbsMaximum(Source);
            float AbsRate = 0f;
            if (AbsMaximum > 0f)
            {
                AbsRate = Source.Abs / AbsMaximum;
            }

            int[] ArrayStatus = GetStatus(Source);
            ArrayStatus[DarkCloud2Attachment.StatusAttack] = (int)(Source.Attack + BuildUpGainedShare * Target.Attack);
            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                ArrayStatus[DarkCloud2Attachment.StatusFirstElement + E] = (int)(Source.ArrayElement[E] + BuildUpGainedShare * Target.ArrayElement[E]);
            }

            CheckLimits(Target, ArrayStatus);
            Source.ChangeDefinition(Target);
            SetStatus(Source, ArrayStatus);
            Source.Special = JoinSpecials(Source.Special, Target.Special);
            Source.Level = 0;
            Source.Abs = WeaponGrowth.GetAbsMaximum(Source) * AbsRate;
        }
    }
}
