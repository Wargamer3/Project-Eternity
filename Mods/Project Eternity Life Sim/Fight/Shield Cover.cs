namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One Shield Block against the damage of an effect: who blocks, the creature whose damage the shield prevents, and the shield as it was raised then.
    public sealed class ShieldCover
    {
        public readonly PlayerCharacter Blocker;
        public readonly PlayerCharacter CoveredCreature;
        // The spell of the shield raised. Null for a shield the blocker holds.
        public readonly ActiveSpell ShieldSpell;
        // How much of the damage the shield already prevented, as that of the first of two hits that deal theirs together.
        public int SpentHardness;
        // What the blocker adds to the Hardness of the shield for this block, as the power of a spell it expends.
        public int AddedHardness;

        public ShieldCover(PlayerCharacter Blocker, PlayerCharacter CoveredCreature)
        {
            this.Blocker = Blocker;
            this.CoveredCreature = CoveredCreature;
            ShieldSpell = Blocker.Combat.RaisedShieldSpell;
        }
    }
}
