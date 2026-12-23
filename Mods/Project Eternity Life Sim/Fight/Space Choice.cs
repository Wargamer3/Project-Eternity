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
        // The creature that moves instead of the chooser, the whole distance in the direction of the space (EncounterChosenMovement). Null when the chooser goes there itself.
        public readonly PlayerCharacter MovedCreature;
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

        public SpaceChoice(PlayerCharacter Chooser, string Prompt, Vector3 Origin, int DistanceFeet, PlayerCharacter MovedCreature)
            : this(Chooser, Prompt, Origin, DistanceFeet, false)
        {
            this.MovedCreature = MovedCreature;
        }

        // The creature that takes the space.
        public PlayerCharacter GetMover()
        {
            if (MovedCreature != null)
            {
                return MovedCreature;
            }

            return Chooser;
        }

        // Where the creature ends when the point is chosen: at the point, or the whole distance toward it for a creature that is moved.
        public Vector3 GetDestination(Vector3 Point)
        {
            if (MovedCreature == null)
            {
                return Point;
            }

            Vector3 Direction = Point - Origin;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .01f)
            {
                return Origin;
            }

            return Origin + Vector3.Normalize(Direction) * PracticeMath.ToUnits(DistanceFeet);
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
