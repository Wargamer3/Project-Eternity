using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Strike that throws the weapon in hand in an encounter, as a javelin, or a dagger its holder chooses to throw. The weapon leaves the hand and falls where it struck,
    // or waits there to come back at the end of the turn when the stance of the thrower brings it back.
    // The printed strikes of a creature and the attacks made outside an encounter don't lose their weapon.
    public static class WeaponThrow
    {
        public static bool IsThrow(PlayerCharacter Striker, Weapon StrikeWeapon, StrikeChoice Choice)
        {
            return StrikeWeapon.IsRangedStrike(Choice) && StrikeWeapon.CanBeThrown() && Striker.Combat.CombatEncounter != null && Striker.Combat.IsHoldingWeapon(StrikeWeapon);
        }

        // The range increment of the weapon in the hand of the thrower, in feet.
        public static float GetRangeFeet(PlayerCharacter Thrower, Weapon ThrownWeapon)
        {
            return Math.Max(ThrownWeapon.ThrownRangeFeet, GetReturningRangeFeet(Thrower, ThrownWeapon)) + Thrower.Combat.ThrownRangeBonusFeet;
        }

        // The penalty of an attack of the character for each range increment beyond the first.
        public static int GetIncrementPenalty(PlayerCharacter Attacker, bool IsThrown)
        {
            if (IsThrown)
            {
                return Attacker.Combat.ThrownIncrementPenalty;
            }

            return PracticeMath.IncrementPenalty;
        }

        public static EncounterWeaponFlight CreateFlight(PlayerCharacter Thrower, Weapon ThrownWeapon)
        {
            bool ReturnsAtTurnEnd = GetReturningRangeFeet(Thrower, ThrownWeapon) > 0f;
            return new EncounterWeaponFlight(Thrower, ThrownWeapon, GetRangeFeet(Thrower, ThrownWeapon), ReturnsAtTurnEnd);
        }

        private static float GetReturningRangeFeet(PlayerCharacter Thrower, Weapon ThrownWeapon)
        {
            CombatStance ThrowerStance = Thrower.Combat.GetActiveStance();
            if (ThrowerStance == null)
            {
                return 0f;
            }

            return ThrowerStance.GetReturningThrowRangeFeet(ThrownWeapon);
        }
    }
}
