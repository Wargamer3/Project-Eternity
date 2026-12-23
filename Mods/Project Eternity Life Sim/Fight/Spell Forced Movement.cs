namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature a spell moves on a degree of its save or of the spell attack, gathered from the effects of its Spell Cast moment: pushed away from the spell user
    // or the origin of the area, pulled toward them, or along the area. It moves in steps of 5 feet and stops at the first creature or solid in its way.
    public sealed class SpellForcedMovement
    {
        // SwapWithSpellUser: the creature and the spell user swap places, whatever the distance. TeleportTowardSpellUser: the creature appears up to the distance closer
        // to the spell user, over what lies between, and no closer than beside it. ChosenBySpellUser: the spell user chooses which way each creature moves, once they all
        // saved (EncounterChosenMovement).
        public enum Directions : byte { AwayFromSpellUser, TowardSpellUser, AwayFromAreaOrigin, TowardAreaOrigin, AlongArea, SwapWithSpellUser, TeleportTowardSpellUser, ChosenBySpellUser }

        // The When of a condition the spell gives a creature whose movement stopped short, and of one it gives only when a solid stopped it.
        public const string StoppedWhen = "MoveStopped";
        public const string StoppedBySolidWhen = "MoveStoppedBySolid";

        public readonly string When;
        public readonly Directions Direction;
        public readonly int DistanceFeet;
        // The spell user chooses how far, up to the distance, as "you can push it up to 10 feet".
        public readonly bool DistanceChosen;

        public SpellForcedMovement(string When, Directions Direction, int DistanceFeet, bool DistanceChosen)
        {
            this.When = When;
            this.Direction = Direction;
            this.DistanceFeet = DistanceFeet;
            this.DistanceChosen = DistanceChosen;
        }
    }
}
