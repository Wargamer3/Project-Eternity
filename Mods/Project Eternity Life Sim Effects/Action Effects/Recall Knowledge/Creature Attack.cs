using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack of a creature as someone who knows the creature tells about it: the damage it deals and how far it reaches, in words.
    public sealed class CreatureAttack
    {
        private const float OrdinaryReachFeet = 5f;
        private const float ShortRangeFeet = 30f;

        public readonly string DamageType;
        private readonly bool IsRanged;
        private readonly float DistanceFeet;

        public CreatureAttack(string DamageType, bool IsRanged, float DistanceFeet)
        {
            this.DamageType = DamageType;
            this.IsRanged = IsRanged;
            this.DistanceFeet = DistanceFeet;
        }

        // The strikes of its stat block, or what a character holds, or the unarmed attacks of a character that holds nothing.
        public static List<CreatureAttack> GetAttacks(PlayerCharacter Creature)
        {
            List<CreatureAttack> ListAttack = new List<CreatureAttack>();
            if (Creature.Combat.Creature != null)
            {
                foreach (BestiaryStrike ListedStrike in Creature.Combat.Creature.ListStrike)
                {
                    ListAttack.Add(new CreatureAttack(ListedStrike.DamageType, ListedStrike.Ranged, ListedStrike.RangeFeet));
                }

                return ListAttack;
            }

            List<Weapon> ListWeapon = Creature.Combat.GetHeldWeapons();
            if (ListWeapon.Count == 0)
            {
                ListWeapon = Creature.UnarmedAttacks.GetWeapons();
            }

            foreach (Weapon UsedWeapon in ListWeapon)
            {
                if (UsedWeapon.WeaponType == Weapon.WeaponTypes.Range)
                {
                    ListAttack.Add(new CreatureAttack(UsedWeapon.DamageType, true, UsedWeapon.FarRange / PracticeMath.FeetToMeters));
                }
                else
                {
                    ListAttack.Add(new CreatureAttack(UsedWeapon.DamageType, false, MeleeReach.GetFeet(Creature, UsedWeapon)));
                }
            }

            return ListAttack;
        }

        // TaughtDamageType: the type to tell, which can be a false one.
        public string Describe(string TaughtDamageType)
        {
            return TaughtDamageType.ToLowerInvariant() + " damage " + GetDistanceText();
        }

        private string GetDistanceText()
        {
            if (IsRanged)
            {
                if (DistanceFeet > ShortRangeFeet)
                {
                    return "from far away";
                }

                return "from a short distance";
            }

            if (DistanceFeet > OrdinaryReachFeet)
            {
                return "with a long reach";
            }

            return "up close";
        }
    }
}
