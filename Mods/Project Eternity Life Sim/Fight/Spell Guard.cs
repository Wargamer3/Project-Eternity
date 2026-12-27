using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The guardian a spell makes, which takes a part of each blow for the creature it protects until it is destroyed.
    public sealed class SpellGuard
    {
        public int HitPoints;
        private readonly int AbsorbedDamage;

        public SpellGuard(int HitPoints, int AbsorbedDamage)
        {
            this.HitPoints = HitPoints;
            this.AbsorbedDamage = AbsorbedDamage;
        }

        // How much of the damage of a blow the guardian takes, which it loses.
        public int Absorb(int BlowDamage)
        {
            int TakenDamage = Math.Min(HitPoints, Math.Min(AbsorbedDamage, BlowDamage));
            HitPoints -= TakenDamage;
            return TakenDamage;
        }
    }
}
