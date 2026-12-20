namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What takes a hit in a creature's place, as a wooden double left in the space it stepped out of: its Hardness and Hit Points hold the damage,
    // and the creature takes only what is left, without the hit's other effects.
    public sealed class AttackAbsorber
    {
        public readonly string Name;
        public readonly int Hardness;
        public readonly int HitPoints;

        public AttackAbsorber(string Name, int Hardness, int HitPoints)
        {
            this.Name = Name;
            this.Hardness = Hardness;
            this.HitPoints = HitPoints;
        }

        // The damage the creature takes once the absorber held what it could.
        public int GetExcessDamage(int Damage)
        {
            int Excess = Damage - Hardness - HitPoints;
            if (Excess < 0)
            {
                return 0;
            }

            return Excess;
        }
    }
}
