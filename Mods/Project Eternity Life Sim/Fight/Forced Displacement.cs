using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature led to a place its mover chose, as by a Reposition.
    public sealed class ForcedDisplacement : ForcedMovement
    {
        // In the frame of the chunk the creature stands in.
        public readonly Vector3 Landing;
        // The creature whose space it can go through. Null for none.
        public readonly PlayerCharacter PassThrough;

        public ForcedDisplacement(PlayerCharacter Mover, PlayerCharacter MovedCreature, float DistanceFeet, Vector3 Landing, PlayerCharacter PassThrough)
            : base(Mover, MovedCreature, DistanceFeet, false)
        {
            this.Landing = Landing;
            this.PassThrough = PassThrough;
        }

        public override void Finish(OverworldEncounter Encounter)
        {
            Encounter.FinishCombatDisplacement(this);
        }
    }
}
