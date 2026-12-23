namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The average damage of a weapon Strike that hits, for the AI previews of activities built on one Strike.
    /// </summary>
    public static class WeaponStrikeEstimate
    {
        public static int GetAverageHitDamage(PlayerCharacter Attacker, Weapon StrikeWeapon, int ExtraWeaponDice)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Attacker, StrikeWeapon, 0, 0, false, 0f);
            LifeSimCombatOperations.RunTraits(StrikeWeapon.ListTraits, Roll);

            return (Roll.DiceCount + ExtraWeaponDice) * (Roll.DiceFaces + 1) / 2 + Roll.DamageAbility + Roll.FlatBonus;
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
