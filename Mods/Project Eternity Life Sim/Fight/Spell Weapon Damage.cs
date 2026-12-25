using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage a hit with an attack of the spell user would deal, for an action that deals it without a Strike.
    public static class SpellWeaponDamage
    {
        // First for the attack it holds first, Second for the other one, Best for the one whose hit deals the most.
        public static Weapon GetAttack(PlayerCharacter SpellUser, string Choice)
        {
            List<Weapon> ListAttack = FightRoll.WeaponsOf(SpellUser);
            if (Choice == "Second" && ListAttack.Count > 1)
            {
                return ListAttack[1];
            }

            Weapon ChosenAttack = SpellUser.Combat.CurrentWeapon();
            if (Choice != "Best")
            {
                return ChosenAttack;
            }

            double HighestDamage = 0d;
            foreach (Weapon OwnedAttack in ListAttack)
            {
                double AverageDamage = 0d;
                foreach (DamagePacket HitDamage in GetDamage(SpellUser, OwnedAttack))
                {
                    AverageDamage += HitDamage.Count * (HitDamage.Faces + 1) / 2d + HitDamage.Flat;
                }

                if (AverageDamage > HighestDamage)
                {
                    HighestDamage = AverageDamage;
                    ChosenAttack = OwnedAttack;
                }
            }

            return ChosenAttack;
        }

        public static List<DamagePacket> GetDamage(PlayerCharacter SpellUser, Weapon Attack)
        {
            return SpellUser.Combat.CombatEncounter.Fight.Strikes.GetHitDamage(SpellUser, SpellUser, Attack);
        }
    }
}
