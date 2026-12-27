using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The double of a creature that a spell makes fight for its user: it strikes as the creature does, but has none of its abilities.
    public static class SpellDuplicate
    {
        // DealsHalfDamage: a flawed double, whose blows have half the dice and half the bonus.
        public static BestiaryEntry CreateDouble(PlayerCharacter Target, int HitPoints, bool DealsHalfDamage)
        {
            BestiaryEntry Double = SpellDecoy.CreateDouble(Target);
            Double.Name = "Double of " + Target.Name;
            Double.HitPoints = HitPoints;
            if (Target.Combat.Creature != null)
            {
                foreach (BestiaryStrike OwnStrike in Target.Combat.Creature.ListStrike)
                {
                    BestiaryStrike DoubleStrike = CreateStrike(OwnStrike.Name, OwnStrike.AttackBonus, OwnStrike.Damage, OwnStrike.DamageType, DealsHalfDamage);
                    DoubleStrike.Ranged = OwnStrike.Ranged;
                    DoubleStrike.RangeFeet = OwnStrike.RangeFeet;
                    DoubleStrike.WeaponModel = OwnStrike.WeaponModel;
                    Double.ListStrike.Add(DoubleStrike);
                }

                return Double;
            }

            // A character strikes with the weapon it holds.
            Weapon HeldWeapon = Target.Combat.EquippedWeapon();
            if (HeldWeapon != null)
            {
                string Damage = HeldWeapon.Damage + "+" + Math.Max(0, Target.STR);
                Double.ListStrike.Add(CreateStrike(HeldWeapon.Name, PracticeMath.AttackBonus(Target, HeldWeapon), Damage, HeldWeapon.DamageType, DealsHalfDamage));
            }

            return Double;
        }

        private static BestiaryStrike CreateStrike(string Name, int AttackBonus, string Damage, string DamageType, bool DealsHalfDamage)
        {
            BestiaryStrike DoubleStrike = new BestiaryStrike();
            DoubleStrike.Name = Name;
            DoubleStrike.AttackBonus = AttackBonus;
            DoubleStrike.DamageType = DamageType;
            DoubleStrike.Damage = Damage;
            if (DealsHalfDamage)
            {
                DoubleStrike.Damage = GetHalfDamage(Damage);
            }

            return DoubleStrike;
        }

        // Half the average of the damage, as a fixed amount.
        private static string GetHalfDamage(string Damage)
        {
            return Math.Max(1, PracticeMath.ParseDamage(Damage).GetAverage() / 2).ToString();
        }
    }
}
