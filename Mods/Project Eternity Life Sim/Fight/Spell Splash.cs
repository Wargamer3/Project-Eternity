namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage a spell attack splashes on its target and on the creatures around it, as a ball of earth that bursts. Rolled once for all of them, never doubled.
    // Gathered from the effects of the Spell Cast moment.
    public sealed class SpellSplash
    {
        // The degrees of the attack, separated by |, that splash.
        public readonly string When;
        public readonly DamagePacket Damage;
        public readonly int RangeFeet;

        public SpellSplash(string When, DamagePacket Damage, int RangeFeet)
        {
            this.When = When;
            this.Damage = Damage;
            this.RangeFeet = RangeFeet;
        }
    }
}
