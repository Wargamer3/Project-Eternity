namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a degree of its save, the attacker whose attack triggered the reaction spell takes the damage if that attack roll ends at a degree or worse.
    public sealed class SpellAttackBacklash
    {
        // The result of the save that gives the backlash, as a spell condition names it.
        public readonly string When;
        public readonly StrikeDegree MaxAttackDegree;
        public readonly DamagePacket Damage;

        public SpellAttackBacklash(string When, StrikeDegree MaxAttackDegree, DamagePacket Damage)
        {
            this.When = When;
            this.MaxAttackDegree = MaxAttackDegree;
            this.Damage = Damage;
        }
    }
}
