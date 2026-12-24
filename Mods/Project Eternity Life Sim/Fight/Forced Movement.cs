namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature about to be moved by another one, as by a Shove or a wave, and how far it goes at most: a reaction of the creature can shorten it, as a blade driven
    // into the ground.
    public abstract class ForcedMovement
    {
        public readonly PlayerCharacter Mover;
        public readonly PlayerCharacter MovedCreature;
        public readonly float DistanceFeet;
        public float AllowedFeet;

        protected ForcedMovement(PlayerCharacter Mover, PlayerCharacter MovedCreature, float DistanceFeet)
        {
            this.Mover = Mover;
            this.MovedCreature = MovedCreature;
            this.DistanceFeet = DistanceFeet;
            AllowedFeet = DistanceFeet;
        }

        public abstract void Finish(OverworldEncounter Encounter);
    }
}
