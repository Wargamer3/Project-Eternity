using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a creature's hindered Stride goes, as a spell user chooses it for a creature its illusions lead astray. The Stride goes as planned when it keeps it.
    // A chooser without a player chooses at once (OverworldEncounter.IsChoosingStrideDestination).
    public sealed class MovementDestinationChoice
    {
        public readonly PlayerCharacter Chooser;
        public readonly PlayerCharacter Mover;
        public bool Answered;
        public bool HasDestination;
        // In the frame of the mover's chunk.
        public Vector3 Destination;

        public MovementDestinationChoice(PlayerCharacter Chooser, PlayerCharacter Mover)
        {
            this.Chooser = Chooser;
            this.Mover = Mover;
        }

        public void Choose(Vector3 Destination)
        {
            this.Destination = Destination;
            HasDestination = true;
            Answered = true;
        }

        public void Keep()
        {
            HasDestination = false;
            Answered = true;
        }
    }
}
