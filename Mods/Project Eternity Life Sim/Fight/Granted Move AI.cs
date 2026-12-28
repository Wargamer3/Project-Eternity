using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The move an AI combatant makes when one is granted to it: away from the creature that threatens it, through an enemy when the move is made for that, next to its
    /// target when the move goes there at once, or to where its Stride would go. One already in reach of its target stays, unless its spell needs the move. One that
    /// follows a creature stops beside its target, and one that is taken to safety only goes when it is badly hurt.
    /// </summary>
    public static class GrantedMoveAI
    {
        private const int Directions = 16;

        // True when the move started or was made.
        public static bool ChooseMove(OverworldEncounter Encounter, GrantedMove Move)
        {
            // The AI doesn't pick spaces for a draw to choose from, or for later.
            if (Move.Rules.PickedDestinations > 0)
            {
                return false;
            }

            if (Move.Mover.Combat.IsIncarnate)
            {
                return IncarnateAI.ChooseDepartureMove(Encounter, Move);
            }

            List<GrantedMoveRules.Moves> ListPossibleMove = GrantedMoveStart.GetPossibleMoves(Encounter, Move);
            if (ListPossibleMove.Contains(GrantedMoveRules.Moves.Stand))
            {
                return Encounter.GrantedMoves.Choose(Move.Mover, GrantedMoveRules.Moves.Stand, Move.Mover.Position);
            }

            foreach (GrantedMoveRules.Moves PossibleMove in ListPossibleMove)
            {
                // The AI only leaves the ground for a move that is nothing else, and never glides.
                bool IsUsed = !LeavesGround(PossibleMove) || Move.Rules.AllowedMoves == PossibleMove;
                if (IsUsed && PossibleMove != GrantedMoveRules.Moves.Glide && ChooseDestination(Encounter, Move, PossibleMove))
                {
                    return true;
                }
            }

            return false;
        }

        // True for a move through the air, under the ground or through walls.
        private static bool LeavesGround(GrantedMoveRules.Moves Kind)
        {
            return Kind == GrantedMoveRules.Moves.Fly || Kind == GrantedMoveRules.Moves.Burrow || Kind == GrantedMoveRules.Moves.Passage;
        }

        private static bool ChooseDestination(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind)
        {
            PlayerCharacter Mover = Move.Mover;
            if (Move.Threat != null)
            {
                Vector3 ThreatPosition = CombatFrame.PositionSeenBy(Mover, Move.Threat);
                return Encounter.GrantedMoves.Choose(Mover, Kind, FightStand.Point(Mover, ThreatPosition, GetFlatDistance(Mover.Position, ThreatPosition) + GetDistance(Move, Kind)));
            }

            PlayerCharacter Target = GetTarget(Encounter, Move);
            if (Target == null)
            {
                return false;
            }

            if (Move.FollowedMove != null && Move.Rules.Ending == GrantedMoveRules.Endings.InFollowedDirection)
            {
                float Distance = Math.Min(GetDistance(Move, Kind), GetFollowedDistance(Mover, Target, Move.FollowedMove));
                Vector2 Direction = Move.FollowedMove.GetDirectionFor(Mover);
                return Distance > 0f && Encounter.GrantedMoves.Choose(Mover, Kind, Mover.Position + new Vector3(Direction, 0f) * Distance);
            }

            // Only one that shoots goes behind cover: the others go to their target.
            if (Move.Rules.Ending == GrantedMoveRules.Endings.BehindCover)
            {
                Weapon HeldWeapon = Mover.Combat.CurrentWeapon();
                return HeldWeapon != null && HeldWeapon.WeaponType == Weapon.WeaponTypes.Range && LeaveTarget(Encounter, Move, Kind, Target);
            }

            if (Move.Rules.Ending == GrantedMoveRules.Endings.Safe || Move.Rules.Ending == GrantedMoveRules.Endings.AwayFromEnemies)
            {
                return Mover.CurrentHP * 2 < Mover.MaxHP && LeaveTarget(Encounter, Move, Kind, Target);
            }

            return ApproachTarget(Encounter, Move, Kind, Target) || (!Move.CanBeLeftOut(Encounter) && LeaveTarget(Encounter, Move, Kind, Target));
        }

        // The creature the spell of the move is cast at when the mover fights it, or the one it would fight.
        private static PlayerCharacter GetTarget(OverworldEncounter Encounter, GrantedMove Move)
        {
            if (Move.Target != null && Move.Target.CurrentHP > 0 && Encounter.Fight.Relations.IsHostile(Move.Mover, Move.Target))
            {
                return Move.Target;
            }

            return ApproachAI.GetTargetBesides(Move.Mover, Move.Rules.LeftCreature);
        }

        private static bool ApproachTarget(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, PlayerCharacter Target)
        {
            PlayerCharacter Mover = Move.Mover;
            if (Move.Rules.Crossing == GrantedMoveRules.Crossings.OneEnemy && Encounter.GrantedMoves.Choose(Mover, Kind, GetPointBeyond(Mover, Target)))
            {
                return true;
            }

            if (Encounter.GetAIStrikeWeapon(Mover, Target) != null && Move.CanBeLeftOut(Encounter))
            {
                return false;
            }

            if (GoesStraight(Kind))
            {
                foreach (Vector3 FreeSpace in GetSpacesBeside(Encounter.Fight, Mover, Target))
                {
                    if (Encounter.GrantedMoves.Choose(Mover, Kind, FreeSpace))
                    {
                        return true;
                    }
                }

                return false;
            }

            Vector3 Destination = ApproachAI.GetDestination(Mover, Target);
            if (!GrantedMoveEnding.IsAllowed(Encounter, Move, Destination))
            {
                // Where it would rather strike from isn't a place the move can end at, as for a charge by a creature that also shoots: it goes beside its target.
                // One that must end beside an ally goes there.
                PlayerCharacter BesideCreature = Target;
                if (Move.Rules.Ending == GrantedMoveRules.Endings.NextToTarget && Move.Target != null)
                {
                    BesideCreature = Move.Target;
                }

                List<Vector3> ListSpace = GetSpacesBeside(Encounter.Fight, Mover, BesideCreature);
                if (ListSpace.Count > 0)
                {
                    Destination = ListSpace[0];
                }
            }

            if (ApproachAI.IsAt(Mover, Destination))
            {
                return false;
            }

            // A Step or a Leap doesn't stop on the way to a destination out of its reach, as a Stride does.
            float Distance = GetDistance(Move, Kind);
            Vector3 Way = Destination - Mover.Position;
            if ((Kind == GrantedMoveRules.Moves.Step || Kind == GrantedMoveRules.Moves.Leap) && Way.Length() > Distance)
            {
                Destination = Mover.Position + Vector3.Normalize(Way) * Distance;
            }

            if (!Encounter.GrantedMoves.Choose(Mover, Kind, Destination))
            {
                return false;
            }

            if (Kind == GrantedMoveRules.Moves.Stride)
            {
                Move.ApproachedCreature = Target;
            }

            return true;
        }

        // True when going the way the creature went brings the follower nearer to a target it can't strike from where it stands.
        public static bool IsWorthFollowing(PlayerCharacter Follower, CreatureMove FollowedMove)
        {
            PlayerCharacter Target = ApproachAI.GetTarget(Follower);
            return Target != null && Follower.Combat.CombatEncounter.GetAIStrikeWeapon(Follower, Target) == null && GetFollowedDistance(Follower, Target, FollowedMove) > 0f;
        }

        // True when a move could bring the creature to a target it can't strike from where it stands.
        public static bool IsWorthApproaching(PlayerCharacter Mover)
        {
            PlayerCharacter Target = ApproachAI.GetTarget(Mover);
            return Target != null && Mover.Combat.CombatEncounter.GetAIStrikeWeapon(Mover, Target) == null;
        }

        // How far the follower goes in the direction of the move before it is beside its target. Less than 0 when it would go away from it.
        private static float GetFollowedDistance(PlayerCharacter Follower, PlayerCharacter Target, CreatureMove FollowedMove)
        {
            Vector3 Offset = CombatFrame.PositionSeenBy(Follower, Target) - Follower.Position;
            return Vector2.Dot(new Vector2(Offset.X, Offset.Y), FollowedMove.GetDirectionFor(Follower)) - OverworldEncounter.GetAdjacentDistanceUnits(Follower, Target);
        }

        // A mover that can't come closer to its target, for a move its spell needs, or that is taken to safety: it goes as far from the target as the move lets it.
        private static bool LeaveTarget(OverworldEncounter Encounter, GrantedMove Move, GrantedMoveRules.Moves Kind, PlayerCharacter Target)
        {
            PlayerCharacter Mover = Move.Mover;
            Vector3 Away = Mover.Position - CombatFrame.PositionSeenBy(Mover, Target);
            float AwayAngle = MathF.Atan2(Away.Y, Away.X);
            for (int D = 0; D < Directions; D++)
            {
                // From straight away from the target to both sides.
                float Turn = (D + 1) / 2 * MathHelper.TwoPi / Directions;
                if (D % 2 == 1)
                {
                    Turn = -Turn;
                }

                Vector3 Point = Mover.Position + new Vector3(MathF.Cos(AwayAngle + Turn), MathF.Sin(AwayAngle + Turn), 0f) * GetDistance(Move, Kind);
                Vector3 Arrival;
                if (LandingSpace.GetArrival(Encounter.Fight, Mover, Point, out Arrival) && Encounter.GrantedMoves.Choose(Mover, Kind, Arrival))
                {
                    return true;
                }
            }

            return false;
        }

        // The kinds of moves that go to one point at once, without a path to follow.
        private static bool GoesStraight(GrantedMoveRules.Moves Kind)
        {
            return LeavesGround(Kind) || Kind == GrantedMoveRules.Moves.Teleport || Kind == GrantedMoveRules.Moves.Carry;
        }

        /// <summary>
        /// The free spaces next to the target where the mover could arrive, on the ground or beside one that flies, from the nearest to the mover to the farthest.
        /// </summary>
        public static List<Vector3> GetSpacesBeside(Skirmish Fight, PlayerCharacter Mover, PlayerCharacter Target)
        {
            List<Vector3> ListSpace = new List<Vector3>();
            Vector3 TargetPosition = CombatFrame.PositionSeenBy(Mover, Target);
            bool IsInAir = OverworldEncounter.IsHoldingFlight(Target);
            float Distance = OverworldEncounter.GetAdjacentDistanceUnits(Mover, Target);
            for (int D = 0; D < Directions; D++)
            {
                float Angle = D * MathHelper.TwoPi / Directions;
                Vector3 Point = TargetPosition + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * Distance;
                if (!IsInAir && !LandingSpace.GetGround(Mover, Point, out Point))
                {
                    continue;
                }

                if (!LandingSpace.HoldsBody(Mover, Point) || !Fight.Spells.IsSpaceFree(Point, CombatFrame.FrameOf(Mover), Mover, new List<PlayerCharacter>()))
                {
                    continue;
                }

                int SpaceIndex = 0;
                while (SpaceIndex < ListSpace.Count && Vector3.DistanceSquared(ListSpace[SpaceIndex], Mover.Position) <= Vector3.DistanceSquared(Point, Mover.Position))
                {
                    SpaceIndex++;
                }

                ListSpace.Insert(SpaceIndex, Point);
            }

            return ListSpace;
        }

        private static float GetDistance(GrantedMove Move, GrantedMoveRules.Moves Kind)
        {
            return PracticeMath.ToUnits(Move.GetDistanceFeet(Kind));
        }

        private static float GetFlatDistance(Vector3 From, Vector3 To)
        {
            return new Vector2(To.X - From.X, To.Y - From.Y).Length();
        }

        /// <summary>
        /// The space behind the target, for a move through it.
        /// </summary>
        public static Vector3 GetPointBeyond(PlayerCharacter Mover, PlayerCharacter Target)
        {
            return FightStand.Point(Mover, CombatFrame.PositionSeenBy(Mover, Target), -OverworldEncounter.GetAdjacentDistanceUnits(Mover, Target));
        }
    }
}
