using System;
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
        // The creature that moves can stop every 5 feet before the whole distance.
        public readonly bool MovesUpToDistance;
        // The creature that moves can't go away from the chooser, only toward it or around it.
        public readonly bool CannotMoveAway;
        // The creature that moves teleports to the space instead of going toward it (EncounterChosenTeleport).
        public readonly bool IsTeleport;
        // The chooser must see the space, as one it teleports to.
        public readonly bool NeedsSight;
        // The action of a being that points there. Null when a creature or a zone goes there.
        public readonly IncarnateAction PointedAction;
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

        public SpaceChoice(PlayerCharacter Chooser, string Prompt, Vector3 Origin, int DistanceFeet, PlayerCharacter MovedCreature, bool MovesUpToDistance, bool CannotMoveAway)
            : this(Chooser, Prompt, Origin, DistanceFeet, false)
        {
            this.MovedCreature = MovedCreature;
            this.MovesUpToDistance = MovesUpToDistance;
            this.CannotMoveAway = CannotMoveAway;
        }

        public SpaceChoice(PlayerCharacter Chooser, string Prompt, Vector3 Origin, int DistanceFeet, PlayerCharacter TeleportedCreature)
            : this(Chooser, Prompt, Origin, DistanceFeet, TeleportedCreature, true, false)
        {
            IsTeleport = true;
        }

        public SpaceChoice(PlayerCharacter Chooser, string Prompt, Vector3 Origin, int DistanceFeet, IncarnateAction PointedAction)
            : this(Chooser, Prompt, Origin, DistanceFeet, false)
        {
            this.PointedAction = PointedAction;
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

        // Where the creature ends when the point is chosen: at the point, or the distance toward it for a creature that is moved.
        public Vector3 GetDestination(Vector3 Point)
        {
            if (MovedCreature == null || IsTeleport)
            {
                return Point;
            }

            Vector3 Direction = Point - Origin;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .01f)
            {
                return Origin;
            }

            float DistanceUnits = PracticeMath.ToUnits(DistanceFeet);
            if (MovesUpToDistance)
            {
                float StepUnits = PracticeMath.ToUnits(5f);
                DistanceUnits = Math.Min(DistanceUnits, Math.Max(1f, MathF.Round(Direction.Length() / StepUnits)) * StepUnits);
            }

            return Origin + Vector3.Normalize(Direction) * DistanceUnits;
        }

        // True when the creature that is moved would go away from the chooser, and not around it, though it can't.
        public bool IsForbiddenAway(Vector3 Destination)
        {
            if (!CannotMoveAway)
            {
                return false;
            }

            Vector2 Away = Vector2.Normalize(new Vector2(Origin.X - Chooser.Position.X, Origin.Y - Chooser.Position.Y));
            Vector2 Direction = Vector2.Normalize(new Vector2(Destination.X - Origin.X, Destination.Y - Origin.Y));
            return Vector2.Dot(Away, Direction) > .1f;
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
