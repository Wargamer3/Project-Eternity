namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far a spell lets a creature go on the degree of its result: from the user of the spell, as one held by a rope, or from the place where the spell caught it, as one
    // chained to the ground.
    public sealed class SpellLeash
    {
        // What the creature can't go away from.
        public enum Anchors : byte { SpellUser, CastPlace }

        // Who is on the leash: the creature, the user of the spell, tied to the creature, or both to each other.
        public enum TiedCreatures : byte { Target, SpellUser, Both }

        public readonly string When;
        public readonly Anchors Anchor;
        public readonly TiedCreatures Tied;
        // 0 for the distance between the creature and the user of the spell as the spell takes hold.
        public readonly int LengthFeet;
        // The creature is dragged behind its anchor instead of the spell ending when that one goes too far.
        public readonly bool DragsCreature;

        public SpellLeash(string When, Anchors Anchor, TiedCreatures Tied, int LengthFeet, bool DragsCreature)
        {
            this.When = When;
            this.Anchor = Anchor;
            this.Tied = Tied;
            this.LengthFeet = LengthFeet;
            this.DragsCreature = DragsCreature;
        }
    }
}
