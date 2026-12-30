namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature a spell moves on a degree of its save or of the spell attack, gathered from the effects of its Spell Cast moment: pushed away from the spell user
    // or the origin of the area, pulled toward them, or along the area. It moves in steps of 5 feet and stops at the first creature or solid in its way.
    public sealed class SpellForcedMovement
    {
        // SwapWithSpellUser: the creature and the spell user swap places, whatever the distance. TeleportTowardSpellUser: the creature appears up to the distance closer
        // to the spell user, over what lies between, and no closer than beside it. ChosenBySpellUser: the spell user chooses which way each creature moves, once they all
        // saved (EncounterChosenMovement). TeleportChosenBySpellUser: the spell user can teleport the creature to a free space it chooses within the distance
        // (EncounterChosenTeleport). TossChosenBySpellUser: the spell user throws the creature to a free space it chooses within the distance of itself, where it lands on
        // its feet (EncounterChosenToss). RepositionedBySpellUser: the spell user moves the creature to a space it chooses within the distance and within its reach, as a
        // Reposition does (EncounterChosenReposition), and RepositionedThroughSpellUser can lead it through the space of the spell user.
        // TeleportAtRandom: the creature appears in a free space drawn within the distance. TeleportOutOfOtherArea: it comes out of one of the areas of the spell drawn at random,
        // instead of the one it leaves (BlindTeleport). AsSpellUserMoved: the creature goes the same way as the spell user since the cast, and as far, up to the distance.
        public enum Directions : byte
        {
            AwayFromSpellUser, TowardSpellUser, AwayFromAreaOrigin, TowardAreaOrigin, AlongArea, SwapWithSpellUser, TeleportTowardSpellUser, ChosenBySpellUser,
            TeleportChosenBySpellUser, TossChosenBySpellUser, RepositionedBySpellUser, RepositionedThroughSpellUser, IntoLine, TeleportAtRandom,
            TeleportOutOfOtherArea, AsSpellUserMoved
        }

        // The When of a condition the spell gives a creature whose movement stopped short, and of one it gives only when a solid stopped it.
        public const string StoppedWhen = "MoveStopped";
        public const string StoppedBySolidWhen = "MoveStoppedBySolid";
        // The When of damage a creature takes for each foot it had left to move when a solid stopped it.
        public const string StoppedBySolidPerFootWhen = "MoveStoppedBySolidPerFoot";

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

        // True when the spell user chooses which way or where the creature goes.
        public bool IsChosen()
        {
            return Direction == Directions.ChosenBySpellUser || Direction == Directions.TeleportChosenBySpellUser || Direction == Directions.TossChosenBySpellUser || IsReposition();
        }

        public bool IsReposition()
        {
            return Direction == Directions.RepositionedBySpellUser || Direction == Directions.RepositionedThroughSpellUser;
        }
    }
}
