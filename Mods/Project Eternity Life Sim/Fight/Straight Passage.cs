using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A granted move in a straight line whatever stands on the way: under the ground for a creature that burrows, or through walls and rocks for one that passes through
    /// solids. It ends on the ground, in a free space.
    /// </summary>
    public static class StraightPassage
    {
        private const float CheckedStepFeet = 2.5f;

        // Null, with the reason in the fight's last result, when the mover can't go there.
        public static EncounterSequence Begin(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            Vector3 Way = Destination - Mover.Position;
            float Length = new Vector2(Way.X, Way.Y).Length();
            if (Length < 1f || Length > Move.GetDistanceUnits(Kind) + .01f)
            {
                Encounter.Fight.ShowPrompt("Choose a space within " + Move.GetDistanceFeet(Kind) + " feet in a straight line.");
                return null;
            }

            if (!LandingSpace.IsOnGround(Mover, Destination) || !LandingSpace.HoldsBody(Mover, Destination) || !IsFree(Encounter, Mover, Destination))
            {
                Encounter.Fight.ShowPrompt("There is no room there.");
                return null;
            }

            string ActionName = "Stride";
            float DepthUnits = 0f;
            if (Kind == GrantedMoveRules.Moves.Burrow)
            {
                ActionName = "Burrow";
                DepthUnits = PhysicsManager.CharacterLength;
                if (!DiggableGround.IsAt(Mover, Destination))
                {
                    Encounter.Fight.ShowPrompt("Choose open ground that is neither rock nor water.");
                    return null;
                }
            }
            else if (!HasFreeWay(Encounter, Mover, Way, Length))
            {
                Encounter.Fight.ShowPrompt("A creature is in the way.");
                return null;
            }

            if (!GrantedMoveEnding.CheckEnd(Encounter, Move, Destination))
            {
                return null;
            }

            Move.SpentUnits = Length;
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Mover).AddText(" used ").AddAction(ActionName).AddText("."));
            EncounterPassageStep PassageStep = new EncounterPassageStep(Mover, Destination, DepthUnits);
            EncounterMovementStepStart PassageStart = new EncounterMovementStepStart(Encounter, Mover, PassageStep, Move.Rules.ProvokesReactions, false);
            return Encounter.Fight.StartAction(CreatureAction.CreateMove(Mover, ActionName, CreatureAction.Scopes.Part), PassageStart);
        }

        // Solids don't stop the mover, but the creatures and the barriers of spells do.
        private static bool HasFreeWay(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 Way, float Length)
        {
            float StepUnits = PracticeMath.ToUnits(CheckedStepFeet);
            for (float D = StepUnits; D < Length; D += StepUnits)
            {
                if (!IsFree(Encounter, Mover, Mover.Position + Way * (D / Length)))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsFree(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 Point)
        {
            return Encounter.Fight.Spells.IsSpaceFree(Point, CombatFrame.FrameOf(Mover), Mover, new List<PlayerCharacter>());
        }
    }
}
