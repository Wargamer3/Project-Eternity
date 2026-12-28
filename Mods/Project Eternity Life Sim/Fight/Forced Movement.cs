namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature about to be moved by another one, as by a Shove or a wave, and how far it goes at most: a reaction of the creature can shorten it, as a blade driven
    // into the ground.
    public abstract class ForcedMovement
    {
        public readonly PlayerCharacter Mover;
        public readonly PlayerCharacter MovedCreature;
        public readonly float DistanceFeet;
        // True when a check of the mover decided it, as a Shove.
        public readonly bool FollowsCheck;
        public float AllowedFeet;

        protected ForcedMovement(PlayerCharacter Mover, PlayerCharacter MovedCreature, float DistanceFeet, bool FollowsCheck)
        {
            this.Mover = Mover;
            this.MovedCreature = MovedCreature;
            this.DistanceFeet = DistanceFeet;
            this.FollowsCheck = FollowsCheck;
            AllowedFeet = DistanceFeet;
        }

        public abstract void Finish(OverworldEncounter Encounter);
    }
}
