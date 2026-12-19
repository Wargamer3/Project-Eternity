using System;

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
        public static bool AddAbs(OwnedWeapon Weapon, float Amount, bool IsRidepod, Random LevelRandom)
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

            return LevelUpWeapon(Weapon, LevelRandom);
        }

        /// <summary>
        /// CBattleCharaInfo::AddAbsRate: Rate of the maximum added to the gauge (a weapon running out of WHP loses a tenth), under 1 emptied,
        /// kept under the maximum, then the level checked. Not for the ridepod.
        /// </summary>
        public static bool AddAbsRate(OwnedWeapon Weapon, float Rate, Random LevelRandom)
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

            return LevelUpWeapon(Weapon, LevelRandom);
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
        private static bool LevelUpWeapon(OwnedWeapon Weapon, Random LevelRandom)
        {
            if (!IsLevelUp(Weapon))
            {
                return false;
            }

            LevelUp(Weapon, LevelRandom);
            return true;
        }

        /// <summary>
        /// CGameDataUsed::LevelUp: the maximum WHP gains 1 to 3 (to 255) and the WHP keeps its rate if that is more, the attack gains 2 or 3
        /// under level 5 and 1 after (to the weapon's highest), the durability 1, the ABS empties and the level rises. The favoured
        /// attribute of an ally is not in the mod; each level adds the weapon's fusion_point to its synth points (to 999).
        /// </summary>
        public static void LevelUp(OwnedWeapon Weapon, Random LevelRandom)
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
            Weapon.SynthPoints = Math.Min(Math.Max(Weapon.SynthPoints + Weapon.Definition.SynthPointsPerLevel, 0), SynthPointLimit);
            Weapon.Abs = 0f;
            Weapon.Level = Math.Min(Weapon.Level + 1, MaximumLevel);
        }
    }
}
