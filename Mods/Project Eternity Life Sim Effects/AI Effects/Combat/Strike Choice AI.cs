using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI decides for a Strike besides its attack and its target.
    public static class StrikeChoiceAI
    {
        public static StrikeChoice GetAIStrikeChoice(PlayerCharacter Striker, Weapon StrikeWeapon, PlayerCharacter Target)
        {
            // A creature immune to nonlethal attacks is struck to kill.
            bool UseLethalDamage = Target.Combat.IsImmune(DamageTypeGroups.NonlethalAttacks);
            return new StrikeChoice(UseLethalDamage, GetAIBestDamageType(Striker, StrikeWeapon, PracticeMath.GetVersatileTypes(Striker, StrikeWeapon), Target));
        }

        // The type of damage of the Strike the AI makes with the weapon.
        public static string GetAIStrikeType(PlayerCharacter Striker, Weapon StrikeWeapon, PlayerCharacter Target)
        {
            string ChosenType = GetAIStrikeChoice(Striker, StrikeWeapon, Target).DamageType;
            if (ChosenType.Length > 0)
            {
                return ChosenType;
            }

            return StrikeWeapon.DamageType;
        }

        // The type among those listed whose average hit hurts the target more than the weapon's usual type, or an empty text when none does.
        public static string GetAIBestDamageType(PlayerCharacter Striker, Weapon StrikeWeapon, List<string> ListDamageType, PlayerCharacter Target)
        {
            int HitDamage = WeaponStrikeEstimate.GetAverageHitDamage(Striker, StrikeWeapon, 0);
            StrikeRoll HitRoll = WeaponStrikeEstimate.CreateHitRoll(Striker, StrikeWeapon);
            int BestDamage = LifeSimCombatOperations.GetDamageAfterResistance(Target, StrikeWeapon.DamageType, HitDamage, HitRoll);
            string BestType = string.Empty;
            foreach (string DamageType in ListDamageType)
            {
                int Damage = LifeSimCombatOperations.GetDamageAfterResistance(Target, DamageType, HitDamage, HitRoll);
                if (Damage > BestDamage)
                {
                    BestDamage = Damage;
                    BestType = DamageType;
                }
            }

            return BestType;
        }
    }
}
