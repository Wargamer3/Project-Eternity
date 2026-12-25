using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The average damage of a weapon Strike that hits, for the AI previews of activities built on one Strike.
    /// </summary>
    public static class WeaponStrikeEstimate
    {
        public static int GetAverageHitDamage(PlayerCharacter Attacker, Weapon StrikeWeapon, int ExtraWeaponDice)
        {
            StrikeRoll Roll = GetHitRoll(Attacker, StrikeWeapon);
            return Convert.ToInt32(SpellStrikeEstimate.GetAIHitDamage(Roll)) + ExtraWeaponDice * (Roll.DiceFaces + 1) / 2;
        }

        // The roll of a Strike with the weapon, its traits, the features of the attacker and what it is made of, which the defenses of a target can count against.
        public static StrikeRoll GetHitRoll(PlayerCharacter Attacker, Weapon StrikeWeapon)
        {
            Skirmish Fight = Attacker.Combat.CombatEncounter.Fight;
            StrikeRoll KeptRoll = Fight.AIHitRolls.GetRoll(Attacker, StrikeWeapon);
            if (KeptRoll != null)
            {
                return KeptRoll;
            }

            StrikeRoll Roll = PracticeMath.Prepare(Attacker, StrikeWeapon, 0, 0, false, 0f);
            Roll.AddStrikeMaterial(StrikeWeapon.Material);
            Roll.Attacker = Attacker;
            LifeSimCombatOperations.PlayStrikeMoment(Fight, null, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            Fight.AIHitRolls.Keep(Attacker, StrikeWeapon, Roll);
            return Roll;
        }

        // The weapon in hand when it is a melee weapon, or null.
        public static Weapon GetMeleeWeapon(PlayerCharacter Attacker)
        {
            Weapon HeldWeapon = Attacker.Combat.CurrentWeapon();
            if (HeldWeapon == null || HeldWeapon.WeaponType != Weapon.WeaponTypes.Melee)
            {
                return null;
            }

            return HeldWeapon;
        }
    }
}
