using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage a hit with an attack of the spell user would deal, for an action that deals it without a Strike.
    public static class SpellWeaponDamage
    {
        // First for the attack it holds first, Second for the other one, Best for the one whose hit deals the most. Otherwise the names of an attack of its body, separated
        // by |, as Hoof: the one it has, or its fist.
        public static Weapon GetAttack(PlayerCharacter SpellUser, string Choice)
        {
            List<Weapon> ListAttack = FightRoll.WeaponsOf(SpellUser);
            if (Choice == "Second" && ListAttack.Count > 1)
            {
                return ListAttack[1];
            }

            Weapon ChosenAttack = SpellUser.Combat.CurrentWeapon();
            if (Choice == "First" || Choice == "Second")
            {
                return ChosenAttack;
            }

            if (Choice != "Best")
            {
                return GetBodyAttack(SpellUser, Choice);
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

        private static Weapon GetBodyAttack(PlayerCharacter SpellUser, string AttackNames)
        {
            List<Weapon> ListBodyAttack = SpellUser.UnarmedAttacks.GetWeapons();
            foreach (string AttackName in AttackNames.Split('|'))
            {
                foreach (Weapon BodyAttack in ListBodyAttack)
                {
                    if (BodyAttack.Name == AttackName)
                    {
                        return BodyAttack;
                    }
                }
            }

            return ListBodyAttack[0];
        }

        public static List<DamagePacket> GetDamage(PlayerCharacter SpellUser, Weapon Attack)
        {
            return SpellUser.Combat.CombatEncounter.Fight.Strikes.GetHitDamage(SpellUser, SpellUser, Attack);
        }
    }
}
