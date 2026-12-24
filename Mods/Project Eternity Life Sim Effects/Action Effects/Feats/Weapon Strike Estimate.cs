namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The average damage of a weapon Strike that hits, for the AI previews of activities built on one Strike.
    /// </summary>
    public static class WeaponStrikeEstimate
    {
        public static int GetAverageHitDamage(PlayerCharacter Attacker, Weapon StrikeWeapon, int ExtraWeaponDice)
        {
            StrikeRoll Roll = CreateHitRoll(Attacker, StrikeWeapon);
            return (Roll.DiceCount + ExtraWeaponDice) * (Roll.DiceFaces + 1) / 2 + Roll.DamageAbility + Roll.FlatBonus;
        }

        // The roll of a Strike with the weapon, its traits and what it is made of, which the defenses of a target can count against.
        public static StrikeRoll CreateHitRoll(PlayerCharacter Attacker, Weapon StrikeWeapon)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Attacker, StrikeWeapon, 0, 0, false, 0f);
            Roll.AddStrikeMaterial(StrikeWeapon.Material);
            LifeSimCombatOperations.RunTraits(StrikeWeapon.ListTraits, Roll);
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
