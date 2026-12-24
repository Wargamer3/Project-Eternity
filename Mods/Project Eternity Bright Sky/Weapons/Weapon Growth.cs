using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How a weapon of Dark Cloud 2 grows in the dungeon (CBattleCharaInfo::AddAbs, AddAbsRate, LevelUpWeapon and CGameDataUsed::LevelUp):
    /// its ABS is a float that fills up to abs.max, levelup_exp (the weapon's AbsBase) at first, then levelup_exp + levelup_exp / 2 times the
    /// level it rose from. Once the shown ABS reaches the maximum, the weapon rises a level. The ridepod's arm only adds to its gauge.
    /// </summary>
    public static class WeaponGrowth
    {
        public const int MaximumLevel = 99;

        /// <summary>
        /// CheckParamLimmit: the highest WHP and the highest ABS a weapon can need.
        /// </summary>
        public const int WHPLimit = 255;
        public const float AbsLimit = 99999f;

        /// <summary>
        /// LevelUp's attack gain: 2 (3 from 100 attack) while the weapon is under level 5, 1 after.
        /// </summary>
        public const int EarlyLevelCount = 5;
        public const int StrongAttack = 100;

        /// <summary>
        /// AddFusionPoint's limit for a weapon (the fishing rods go to 9999).
        /// </summary>
        public const int SynthPointLimit = 999;

        /// <summary>
        /// GetDispVolumeForFloat's margin: a fraction under it is shown as the whole number below.
        /// </summary>
        private const float ShownMargin = 0.00005f;

        /// <summary>
        /// LevelUp's htbl: the WHP gain, drawn from ten.
        /// </summary>
        private static readonly int[] ArrayWHPGain = { 1, 1, 1, 1, 1, 2, 2, 2, 3, 3 };

        /// <summary>
        /// The allies who help Max's wrenches, Monica's swords, Max's guns and Monica's armlets at each level.
        /// </summary>
        private static readonly int[] ArrayFavouringAlly = { 0x1, 0xF, 0x10, 0x1A };
        private static readonly string[] ArrayFavouredFileStart = { "wm", "ws", "wg", "wr" };
        private const int ElementDrawRange = 0x11;
        private const int ElementDrawCount = 0x80;

        /// <summary>
        /// abs.max: levelup_exp for a weapon that never rose, then levelup_exp + levelup_exp / 2 x the level it rose from.
        /// </summary>
        public static float GetAbsMaximum(OwnedWeapon Weapon)
        {
            int Base = Weapon.Definition.AbsBase;
            int RisenFrom = Math.Max(0, Weapon.Level - 1);
            return Math.Min(AbsLimit, Base + Base / 2 * RisenFrom);
        }

        /// <summary>
        /// GetDispVolumeForFloat: a gauge's value as shown, rounded up unless its fraction is too small.
        /// </summary>
        public static int GetShownValue(float Value)
        {
            int Whole = (int)Value;
            if (Value - Whole < ShownMargin)
            {
                return Whole;
            }

            return Whole + 1;
        }

        /// <summary>
        /// CBattleCharaInfo::AddAbs: the ridepod's arm adds Amount to its gauge, with no limit and no level. A weapon of Max or Monica adds it
        /// up to its maximum and rises a level once full. Returns true when it rose.
        /// </summary>
        public static bool AddAbs(OwnedWeapon Weapon, float Amount, bool IsRidepod, int AllyNumber, Random LevelRandom)
        {
            if (Weapon == null || Weapon.IsBroken)
            {
                return false;
            }

            if (IsRidepod)
            {
                Weapon.Abs += Amount;
                return false;
            }

            float Maximum = GetAbsMaximum(Weapon);
            Weapon.Abs = Math.Min(Math.Max(Weapon.Abs + Amount, 0f), Maximum);
            if (Maximum == 0f)
            {
                return false;
            }

            return LevelUpWeapon(Weapon, AllyNumber, LevelRandom);
        }

        /// <summary>
        /// CBattleCharaInfo::AddAbsRate: Rate of the maximum added to the gauge (a weapon running out of WHP loses a tenth), under 1 emptied,
        /// kept under the maximum, then the level checked. Not for the ridepod.
        /// </summary>
        public static bool AddAbsRate(OwnedWeapon Weapon, float Rate, int AllyNumber, Random LevelRandom)
        {
            if (Weapon == null || Weapon.IsBroken)
            {
                return false;
            }

            float Maximum = GetAbsMaximum(Weapon);
            Weapon.Abs += Maximum * Rate;
            if (Weapon.Abs < 1f)
            {
                Weapon.Abs = 0f;
            }

            if (Maximum <= Weapon.Abs)
            {
                Weapon.Abs = Maximum;
            }

            return LevelUpWeapon(Weapon, AllyNumber, LevelRandom);
        }

        /// <summary>
        /// CGameDataUsed::IsLevelUp: under level 99, the shown ABS reached its maximum.
        /// </summary>
        public static bool IsLevelUp(OwnedWeapon Weapon)
        {
            return Weapon.Level < MaximumLevel && GetAbsMaximum(Weapon) <= GetShownValue(Weapon.Abs);
        }

        /// <summary>
        /// LevelUpWeapon: a weapon whose ABS is full levels up.
        /// </summary>
        private static bool LevelUpWeapon(OwnedWeapon Weapon, int AllyNumber, Random LevelRandom)
        {
            if (!IsLevelUp(Weapon))
            {
                return false;
            }

            LevelUp(Weapon, AllyNumber, LevelRandom);
            return true;
        }

        /// <summary>
        /// CGameDataUsed::LevelUp: the maximum WHP gains 1 to 3 (to 255) and the WHP keeps its rate if that is more, the attack gains 2 or 3
        /// under level 5 and 1 after, the durability 1 (each to the weapon's highest), the ABS empties and the level rises. Each level adds the
        /// weapon's fusion_point to its synth points (to 999), and the ally who favours the weapon one more and 1 to a random element.
        /// </summary>
        public static void LevelUp(OwnedWeapon Weapon, int AllyNumber, Random LevelRandom)
        {
            float Rate = 0f;
            if (Weapon.MaximumWHP > 0)
            {
                Rate = Weapon.WHP / Weapon.MaximumWHP;
            }

            Weapon.MaximumWHP = Math.Min(Weapon.MaximumWHP + ArrayWHPGain[LevelRandom.Next(ArrayWHPGain.Length)], WHPLimit);
            float RateWHP = Weapon.MaximumWHP * Rate;
            if (RateWHP > Weapon.WHP)
            {
                Weapon.WHP = RateWHP;
            }

            int AttackGain = 1;
            if (Weapon.Level < EarlyLevelCount)
            {
                AttackGain = 2;
                if (Weapon.Attack >= StrongAttack)
                {
                    AttackGain = 3;
                }
            }

            Weapon.Attack += AttackGain;
            if (Weapon.Definition.AttackMaximum > 0)
            {
                Weapon.Attack = Math.Min(Weapon.Attack, Weapon.Definition.AttackMaximum);
            }

            Weapon.Endurance += 1;
            if (Weapon.Definition.EnduranceMaximum > 0)
            {
                Weapon.Endurance = Math.Min(Weapon.Endurance, Weapon.Definition.EnduranceMaximum);
            }

            int SynthPointGain = Weapon.Definition.SynthPointsPerLevel;
            if (IsFavoured(Weapon, AllyNumber))
            {
                ++SynthPointGain;
                RaiseRandomElement(Weapon, LevelRandom);
            }

            Weapon.SynthPoints = Math.Min(Math.Max(Weapon.SynthPoints + SynthPointGain, 0), SynthPointLimit);
            Weapon.Abs = 0f;
            Weapon.Level = Math.Min(Weapon.Level + 1, MaximumLevel);
        }

        /// <summary>
        /// LevelUp's allies: one for each kind of weapon, told by the start of its file's name.
        /// </summary>
        private static bool IsFavoured(OwnedWeapon Weapon, int AllyNumber)
        {
            string FileName = Path.GetFileName(Weapon.Definition.RelativePath);
            for (int A = 0; A < ArrayFavouringAlly.Length; ++A)
            {
                if (ArrayFavouringAlly[A] == AllyNumber)
                {
                    return FileName.StartsWith(ArrayFavouredFileStart[A], StringComparison.Ordinal);
                }
            }

            return false;
        }

        /// <summary>
        /// One of the elements still under its highest value gains 1, drawn as the game draws it.
        /// </summary>
        private static void RaiseRandomElement(OwnedWeapon Weapon, Random LevelRandom)
        {
            int[] ArrayMaximum = Weapon.Definition.ArrayElementMaximum;
            for (int D = 0; D < ElementDrawCount; ++D)
            {
                int Element = LevelRandom.Next(ElementDrawRange) % Weapon.ArrayElement.Length;
                if (Weapon.ArrayElement[Element] < ArrayMaximum[Element])
                {
                    ++Weapon.ArrayElement[Element];
                    return;
                }
            }

            for (int E = 0; E < Weapon.ArrayElement.Length; ++E)
            {
                if (Weapon.ArrayElement[E] < ArrayMaximum[E])
                {
                    ++Weapon.ArrayElement[E];
                    return;
                }
            }
        }
    }
}
