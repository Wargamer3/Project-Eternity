using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A space a creature chooses within a distance of a point, for itself, as where its reaction teleports it or where it re-forms after dispersing into air, or
    // for the zone of its spell.
    // HasDestination is false when the chooser declines. A chooser without a player chooses at once (Spellcast.FindAISpace).
    public sealed class SpaceChoice
    {
        public readonly PlayerCharacter Chooser;
        public readonly string Prompt;
        // In the frame of the chooser's chunk.
        public readonly Vector3 Origin;
        public readonly int DistanceFeet;
        // The spell whose zone goes there instead of the chooser, as an orb it rolls (MovingZoneRules). Null when the chooser goes there itself.
        public readonly ActiveSpell MovedSpell;
        // The chooser must see the space, as one it teleports to.
        public readonly bool NeedsSight;
        public bool Answered;
        public bool HasDestination;
        // In the frame of the chooser's chunk.
        public Vector3 Destination;

        public SpaceChoice(PlayerCharacter Chooser, string Prompt, Vector3 Origin, int DistanceFeet, bool NeedsSight)
        {
            this.Chooser = Chooser;
            this.Prompt = Prompt;
            this.Origin = Origin;
            this.DistanceFeet = DistanceFeet;
            this.NeedsSight = NeedsSight;
        }

        public SpaceChoice(PlayerCharacter Chooser, string Prompt, Vector3 Origin, int DistanceFeet, ActiveSpell MovedSpell)
            : this(Chooser, Prompt, Origin, DistanceFeet, false)
        {
            this.MovedSpell = MovedSpell;
        }

        public void Choose(Vector3 Destination)
        {
            this.Destination = Destination;
            HasDestination = true;
            Answered = true;
        }

        public void Decline()
        {
            HasDestination = false;
            Answered = true;
        }
    }
}
