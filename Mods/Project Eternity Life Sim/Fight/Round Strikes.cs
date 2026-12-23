using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons a creature made Strikes with since its last turn started, its reactions included, for what adds to its first Strike each round. All its unarmed
    // attacks count as one weapon.
    public sealed class RoundStrikes
    {
        private readonly List<Weapon> ListUsedWeapon;
        private bool HasUsedUnarmedAttack;

        public RoundStrikes()
        {
            ListUsedWeapon = new List<Weapon>();
        }

        public void Clear()
        {
            ListUsedWeapon.Clear();
            HasUsedUnarmedAttack = false;
        }

        // Tells the roll whether its Strike is the first of the round, then counts it.
        public void Count(StrikeRoll Roll)
        {
            if (Roll.Weapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                Roll.IsFirstStrikeOfRoundWithWeapon = !HasUsedUnarmedAttack;
                HasUsedUnarmedAttack = true;
                return;
            }

            Roll.IsFirstWeaponStrikeOfRound = ListUsedWeapon.Count == 0;
            Roll.IsFirstStrikeOfRoundWithWeapon = !ListUsedWeapon.Contains(Roll.Weapon);
            if (Roll.IsFirstStrikeOfRoundWithWeapon)
            {
                ListUsedWeapon.Add(Roll.Weapon);
            }
        }
    }
}
