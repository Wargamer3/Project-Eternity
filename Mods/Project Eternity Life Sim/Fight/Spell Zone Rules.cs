namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a zone of a spell does to the creatures and the ground in it, apart from what the skills of its spell do at its moments.
    public sealed class SpellZoneRules
    {
        // The extra feet a creature spends for each foot it moves on the ground in the zone: 1 for difficult terrain, 2 for greater difficult terrain.
        public readonly int ExtraStrideCost;
        // The creatures standing in the zone that the spell can affect get what the spell gives while they stand in it.
        public readonly bool AffectsCreaturesInside;
        // The zone conceals the creatures standing in it, the spell user included, and the creatures outside it from those in it, as smoke.
        public readonly bool Conceals;
        // How often entering the zone affects a creature.
        public readonly SpellZone.EntryLimits EntryLimit;
        // The zone acts on a creature only once per turn, whether it enters it, starts its turn or ends its turn there.
        public readonly bool ActsOncePerTurn;

        public SpellZoneRules(int ExtraStrideCost, bool AffectsCreaturesInside, bool Conceals, SpellZone.EntryLimits EntryLimit, bool ActsOncePerTurn)
        {
            this.ExtraStrideCost = ExtraStrideCost;
            this.AffectsCreaturesInside = AffectsCreaturesInside;
            this.Conceals = Conceals;
            this.EntryLimit = EntryLimit;
            this.ActsOncePerTurn = ActsOncePerTurn;
        }
    }
}
