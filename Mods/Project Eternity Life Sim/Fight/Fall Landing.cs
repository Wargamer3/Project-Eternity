using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature landing from a fall that would hurt it, while the creatures are asked about it (EncounterLanding): how far it fell, the damage the fall deals it
    /// past its resistances, and what the reactions change: that damage prevented, as by one that slows its fall, or less of it, and the creature on its feet.
    /// </summary>
    public sealed class FallLanding
    {
        public readonly PlayerCharacter Creature;
        public readonly float FallFeet;
        private readonly int FallDamage;
        public bool IsDamagePrevented;
        // The feet the fall counts for less.
        public int IgnoredFeet;
        // It takes half of what is left of the damage.
        public bool IsHalved;
        public bool LandsOnFeet;

        public FallLanding(PlayerCharacter Creature, float FallFeet, int FallDamage)
        {
            this.Creature = Creature;
            this.FallFeet = FallFeet;
            this.FallDamage = FallDamage;
        }

        // A fall deals half its feet.
        public int GetDamage()
        {
            int Damage = Math.Max(0, FallDamage - IgnoredFeet / 2);
            if (IsHalved)
            {
                Damage /= 2;
            }

            return Damage;
        }
    }
}
