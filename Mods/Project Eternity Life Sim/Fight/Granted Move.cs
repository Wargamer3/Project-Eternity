using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A move a creature makes without its cost, during its turn or outside it, as a Stride that is part of a spell or a Step a reaction gives. Its player chooses the kind
    /// of move and where it goes, or to stay; the AI chooses for the others (GrantedMoveAI). A move whose destination is set is made at once.
    /// </summary>
    public sealed class GrantedMove
    {
        public readonly PlayerCharacter Mover;
        // The creature the AI moves away from, as an attacker that missed. Null for a move toward its target.
        public readonly PlayerCharacter Threat;
        // The spell or the reaction that gives the move.
        public readonly string SourceName;
        public readonly GrantedMoveRules Rules;
        // The spell the move is part of. Null for a move a reaction gives.
        public readonly ActiveSpell SourceSpell;
        // The creature the spell is cast at. Null when there is none.
        public readonly PlayerCharacter Target;
        // The area of the spell. Null when it has none.
        public readonly SpellDamageArea Area;
        // The move its mover made before this one for the same spell. Null when there is none.
        public readonly GrantedMove PreviousMove;
        // The move of another creature it answers, whose direction it can have to take. Null when there is none.
        public readonly CreatureMove FollowedMove;
        // The creatures carried along with the mover, each keeping its place around it.
        public readonly List<PlayerCharacter> ListCarriedCreature;
        // The destinations picked so far when one of them is drawn at random or when they are kept, in the frame of the mover's chunk.
        public readonly List<Vector3> ListPickedDestination;
        // The start of the move. Null until its destination is chosen.
        public EncounterSequence Start;
        // What the started move passes through. Null before it starts, and for a move that isn't along the ground or through the air.
        public SpaceCrossing Crossing;
        // The way the started move takes along the ground. Null before it starts, and for another move.
        public EncounterGroundMovement GroundMovement;
        // The foe the AI runs to with the move. Null for a move that goes anywhere else.
        public PlayerCharacter ApproachedCreature;
        // How much of its distance the move spends, in world units.
        public float SpentUnits;
        // The flight the move gave a mover without one. Null when it gave none.
        public EncounterFlight GivenFlight;
        public bool IsMade;
        // The spell needed the move, which wasn't made or didn't end where it had to.
        public bool IsMissed;
        // Where the mover stood once the move was over. Null before.
        public FramedPoint EndPoint;
        // Set once the creature has moved or won't.
        public bool Completed;

        public GrantedMove(PlayerCharacter Mover, PlayerCharacter Threat, string SourceName, GrantedMoveRules Rules)
        {
            this.Mover = Mover;
            this.Threat = Threat;
            this.SourceName = SourceName;
            this.Rules = Rules;
            ListCarriedCreature = new List<PlayerCharacter>();
            ListPickedDestination = new List<Vector3>();
        }

        // A move that is part of a spell.
        public GrantedMove(PlayerCharacter Mover, ActiveSpell SourceSpell, PlayerCharacter Target, SpellDamageArea Area, GrantedMove PreviousMove, CreatureMove FollowedMove,
            GrantedMoveRules Rules)
            : this(Mover, null, SourceSpell.CastSpell.Name, Rules)
        {
            this.SourceSpell = SourceSpell;
            this.Target = Target;
            this.Area = Area;
            this.PreviousMove = PreviousMove;
            this.FollowedMove = FollowedMove;
        }

        public bool HasStarted()
        {
            return Start != null;
        }

        // The creature whose space the move passed through. Null when it passed through none.
        public PlayerCharacter GetCrossedCreature()
        {
            if (Crossing == null || !Crossing.HasPassed)
            {
                return null;
            }

            return Crossing.GetFirstCreature();
        }

        // How far the kind of move goes, in feet. 0 for one that has no distance, as to Stand.
        public int GetDistanceFeet(GrantedMoveRules.Moves Kind)
        {
            switch (Kind)
            {
                case GrantedMoveRules.Moves.Step:
                    return Rules.Step.GetDistance(Mover);

                case GrantedMoveRules.Moves.Leap:
                    return Rules.Leap.GetOutcome(Mover, false, 0f, 0).HorizontalFeet;

                case GrantedMoveRules.Moves.Stand:
                    return 0;

                default:
                    return Convert.ToInt32(GetDistanceUnits(Kind) / PracticeMath.ToUnits(1f));
            }
        }

        // How far a move along the ground, through the air or by magic goes, in world units.
        public float GetDistanceUnits(GrantedMoveRules.Moves Kind)
        {
            if (Rules.Distance == GrantedMoveRules.Distances.Remaining)
            {
                if (PreviousMove == null)
                {
                    return 0f;
                }

                return Math.Max(0f, PreviousMove.GetDistanceUnits(Kind) - PreviousMove.SpentUnits);
            }

            if (Kind == GrantedMoveRules.Moves.Fly)
            {
                return Rules.GetDistanceUnits(OverworldEncounter.GetFlySpeedFeet(Mover));
            }

            if (Kind == GrantedMoveRules.Moves.Burrow)
            {
                return Rules.GetDistanceUnits(Mover.Combat.BurrowSpeedFeet);
            }

            return Rules.GetDistanceUnits(PracticeMath.LandSpeedFeet(Mover));
        }

        // True when the distance comes from the Speed of the mover, and gets shorter when that drops on the way.
        public bool FollowsSpeed()
        {
            if (Rules.Distance == GrantedMoveRules.Distances.Remaining)
            {
                return PreviousMove != null && PreviousMove.FollowsSpeed();
            }

            return Rules.Distance != GrantedMoveRules.Distances.Feet;
        }

        // True when its mover can stay where it is without losing the spell: the spell doesn't need the move, or the mover already stands where it must end.
        public bool CanBeLeftOut(OverworldEncounter Encounter)
        {
            if (!Rules.IsNeeded)
            {
                return true;
            }

            return Rules.Ending != GrantedMoveRules.Endings.Anywhere && Mover.CurrentHP > 0 && GrantedMoveEnding.IsAllowed(Encounter, this, Mover.Position);
        }

        // The move is over, or won't be made.
        public void Complete(OverworldEncounter Encounter)
        {
            EndPoint = FramedPoint.GetPlaceOf(Mover);
            bool EndsWell = IsMade && Mover.CurrentHP > 0 && GrantedMoveEnding.IsAllowed(Encounter, this, Mover.Position);
            IsMissed = !EndsWell && !CanBeLeftOut(Encounter);
            Completed = true;
        }
    }
}
