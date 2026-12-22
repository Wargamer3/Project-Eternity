namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A share of the hurt the spell user would take that the creature the spell targets takes instead on a degree of its save, as one that throws itself in front of
    // the blow: half of it or all of it, the spell user left with the Hit Points it says at least. Gathered from the effects of the Spell Cast moment.
    public sealed class SpellHurtShare
    {
        public enum Shares : byte { Half, All }

        public readonly string When;
        public readonly Shares Share;
        // The creature the share brings to 0 Hit Points dies, as from a death effect.
        public readonly bool KillsAtZeroHitPoints;
        public readonly int SpellUserMinimumHitPoints;
        // The hurt the spell user would take, which triggered the spell.
        public readonly HurtEvent Hurt;

        public SpellHurtShare(string When, Shares Share, bool KillsAtZeroHitPoints, int SpellUserMinimumHitPoints, HurtEvent Hurt)
        {
            this.When = When;
            this.Share = Share;
            this.KillsAtZeroHitPoints = KillsAtZeroHitPoints;
            this.SpellUserMinimumHitPoints = SpellUserMinimumHitPoints;
            this.Hurt = Hurt;
        }
    }
}
