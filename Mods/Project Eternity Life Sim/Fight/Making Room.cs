using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The allies that make room for a creature that ends its move in their space, as the smaller friends of a minotaur: each one Steps out of it as a free action.
    /// </summary>
    public static class MakingRoom
    {
        private const int Directions = 16;
        // How much shorter than a whole Step the ally's is, for its path to fit, in world units.
        private const float StepSlack = .5f;

        // True when the move of the creature lets it end in the space of the ally, which has somewhere to Step.
        public static bool IsAllowed(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 End, PlayerCharacter Ally)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Mover);
            if (Move == null || Move.Rules.Crossing != GrantedMoveRules.Crossings.AlliesMakingRoom || Encounter.Fight.Relations.IsHostile(Mover, Ally) || Ally.CurrentHP <= 0)
            {
                return false;
            }

            Vector3 Space;
            return Encounter.CanStepHere(Ally, Move.Rules.Step) && GetSpaceAside(Encounter, Mover, End, Ally, Move.Rules.Step, out Space);
        }

        // The living allies in the space the mover would take at the point.
        public static List<PlayerCharacter> GetAlliesAt(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 End)
        {
            List<PlayerCharacter> ListAlly = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant != Mover && OverworldEncounter.IsInSpaceOf(Mover, End, Combatant, 0f) && IsAllowed(Encounter, Mover, End, Combatant))
                {
                    ListAlly.Add(Combatant);
                }
            }

            return ListAlly;
        }

        // Once the move that ends in the space of allies is over, each of them Steps out of it. Once one did, its body and that of the mover push each other again.
        public static void Follow(OverworldEncounter Encounter, GrantedMove FinishedMove)
        {
            PlayerCharacter LeftCreature = FinishedMove.Rules.LeftCreature;
            if (FinishedMove.Rules.Destination == GrantedMoveRules.Destinations.OutOfTheWay && LeftCreature.Movement.PhysicsDriven)
            {
                LeftCreature.Movement.Physics.StopPassing(LeftCreature);
            }

            if (FinishedMove.Rules.Crossing != GrantedMoveRules.Crossings.AlliesMakingRoom)
            {
                return;
            }

            PlayerCharacter Mover = FinishedMove.Mover;
            List<GrantedMove> ListAllyMove = new List<GrantedMove>();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                bool IsAlly = Combatant != Mover && Combatant.CurrentHP > 0 && !Encounter.Fight.Relations.IsHostile(Mover, Combatant);
                if (IsAlly && SpaceSharing.IsTogether(Mover, Combatant))
                {
                    GrantedMoveRules StepRules = new GrantedMoveRules();
                    StepRules.AllowedMoves = GrantedMoveRules.Moves.Step;
                    StepRules.Step = FinishedMove.Rules.Step;
                    StepRules.Destination = GrantedMoveRules.Destinations.OutOfTheWay;
                    StepRules.LeftCreature = Mover;
                    ListAllyMove.Add(new GrantedMove(Combatant, null, "Make room", StepRules));
                }
            }

            if (ListAllyMove.Count > 0)
            {
                Encounter.GrantedMoves.Offer(ListAllyMove);
            }
        }

        // The nearest space a Step takes the ally to that is out of the one the mover takes at its end. False when there is none.
        public static bool GetSpaceAside(OverworldEncounter Encounter, PlayerCharacter Mover, Vector3 End, PlayerCharacter Ally, EncounterStep AllyStep, out Vector3 Space)
        {
            Vector3 EndForAlly = CombatFrame.PointForCreature(Ally, End, CombatFrame.FrameOf(Mover));
            float StepUnits = PracticeMath.ToUnits(AllyStep.GetDistance(Ally)) - StepSlack;
            float Adjacent = OverworldEncounter.GetAdjacentDistanceUnits(Mover, Ally);
            float FarthestDistance = 0f;
            Space = Ally.Position;
            foreach (Vector3 Arrival in GetSpacesAround(Encounter, Mover, Ally, StepUnits))
            {
                float Distance = new Vector2(Arrival.X - EndForAlly.X, Arrival.Y - EndForAlly.Y).Length();
                if (Distance >= Adjacent - 1f && Distance > FarthestDistance)
                {
                    FarthestDistance = Distance;
                    Space = Arrival;
                }
            }

            return FarthestDistance > 0f;
        }

        private static List<Vector3> GetSpacesAround(OverworldEncounter Encounter, PlayerCharacter Mover, PlayerCharacter Ally, float StepUnits)
        {
            List<PlayerCharacter> ListLeavingCreature = new List<PlayerCharacter>();
            ListLeavingCreature.Add(Mover);
            List<Vector3> ListSpace = new List<Vector3>();
            for (int D = 0; D < Directions; D++)
            {
                float Angle = D * MathHelper.TwoPi / Directions;
                Vector3 Ground;
                Vector3 Point = Ally.Position + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * StepUnits;
                bool HasRoom = LandingSpace.GetGround(Ally, Point, out Ground) && LandingSpace.HoldsBody(Ally, Ground);
                if (HasRoom && Encounter.Fight.Spells.IsSpaceFree(Ground, CombatFrame.FrameOf(Ally), Ally, ListLeavingCreature))
                {
                    ListSpace.Add(Ground);
                }
            }

            return ListSpace;
        }
    }
}
