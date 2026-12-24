using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where a creature that arrives somewhere without walking there can stand, as one that teleports or that a wind sets down. The points are in the frame of its chunk.
    /// </summary>
    public static class LandingSpace
    {
        private const int Directions = 16;
        private const float FarthestSpaceFeet = 60f;

        // The ground near the height of the point, as a floor, or else the open ground under or over it. False where there is none its body fits on.
        public static bool GetGround(PlayerCharacter Creature, Vector3 Point, out Vector3 Ground)
        {
            Vector3 OpenGround = Point;
            OpenGround.Z = CombatFrame.GetStandingHeight(CombatFrame.FrameOf(Creature), Point);
            if (!Creature.Movement.PhysicsDriven)
            {
                Ground = OpenGround;
                return true;
            }

            return Creature.Movement.Physics.GetRestingPoint(Creature, Point, out Ground) || Creature.Movement.Physics.GetRestingPoint(Creature, OpenGround, out Ground);
        }

        // True when the creature would stand on the ground at the point.
        public static bool IsOnGround(PlayerCharacter Creature, Vector3 Point)
        {
            Vector3 Ground;
            return GetGround(Creature, Point, out Ground) && Math.Abs(Ground.Z - Point.Z) <= PhysicsManager.CharacterStepHeight;
        }

        // True when the ground holds the creature where it is, no farther than the gap: under its middle or, on a slope, under a side of its body.
        public static bool StandsOnGround(PlayerCharacter Creature, float GapUnits)
        {
            if (!Creature.Movement.PhysicsDriven)
            {
                return false;
            }

            Vector3 Ground;
            if (Creature.Movement.Physics.GetJumpGround(Creature, Creature.Position, out Ground) && Math.Abs(Creature.Position.Z - Ground.Z) <= GapUnits)
            {
                return true;
            }

            return Creature.Movement.Physics.GetRestingPoint(Creature, Creature.Position, out Ground) && Math.Abs(Creature.Position.Z - Ground.Z) <= GapUnits;
        }

        // Where the body rests when the point is on the ground, as a little over it on a slope. A point in the air stays as it is.
        public static Vector3 GetRestingPlace(PlayerCharacter Creature, Vector3 Point)
        {
            Vector3 Ground;
            if (GetGround(Creature, Point, out Ground) && Math.Abs(Ground.Z - Point.Z) <= PhysicsManager.CharacterStepHeight)
            {
                return Ground;
            }

            return Point;
        }

        // True when no solid is where the body of the creature would be at the point, on the ground or in the air. It is checked just over the ground it would touch.
        public static bool HoldsBody(PlayerCharacter Creature, Vector3 Point)
        {
            return !Creature.Movement.PhysicsDriven || Creature.Movement.Physics.IsTraversalStepClear(Creature, Point + Vector3.UnitZ, Point + Vector3.UnitZ * .5f);
        }

        // True when nothing stops the body of the creature on its way over the landing, then down to it.
        public static bool CanFallTo(PlayerCharacter Creature, Vector3 Landing)
        {
            if (!Creature.Movement.PhysicsDriven)
            {
                return true;
            }

            PhysicsManager Physics = Creature.Movement.Physics;
            Vector3 OverLanding = new Vector3(Landing.X, Landing.Y, Creature.Position.Z);
            return Physics.IsTraversalStepClear(Creature, Creature.Position, OverLanding) && Physics.IsTraversalStepClear(Creature, OverLanding, Landing + Vector3.UnitZ);
        }

        // Where the creature arrives when it is sent to the point: on the ground there, or at its height when it flies. False when it has no room for it.
        public static bool GetArrival(Skirmish Fight, PlayerCharacter Creature, Vector3 Point, out Vector3 Arrival)
        {
            if (OverworldEncounter.IsHoldingFlight(Creature))
            {
                Arrival = Point;
                if (!HoldsBody(Creature, Point))
                {
                    return false;
                }
            }
            else if (!GetGround(Creature, Point, out Arrival))
            {
                return false;
            }

            return Fight.Spells.IsSpaceFree(Arrival, CombatFrame.FrameOf(Creature), Creature, new List<PlayerCharacter>());
        }

        // The arrival at the point, or in the free space nearest to it when something else takes that one.
        public static bool GetNearestArrival(Skirmish Fight, PlayerCharacter Creature, Vector3 Point, out Vector3 Arrival)
        {
            if (GetArrival(Fight, Creature, Point, out Arrival))
            {
                return true;
            }

            for (float F = 2.5f; F <= FarthestSpaceFeet; F += 2.5f)
            {
                for (int D = 0; D < Directions; D++)
                {
                    if (GetArrival(Fight, Creature, Point + GetDirection(D) * PracticeMath.ToUnits(F), out Arrival))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The arrivals at the distance around the creature, one for each direction that has room.
        public static List<Vector3> GetArrivalsAround(Skirmish Fight, PlayerCharacter Creature, float DistanceUnits)
        {
            List<Vector3> ListArrival = new List<Vector3>();
            for (int D = 0; D < Directions; D++)
            {
                Vector3 Arrival;
                if (GetArrival(Fight, Creature, Creature.Position + GetDirection(D) * DistanceUnits, out Arrival))
                {
                    ListArrival.Add(Arrival);
                }
            }

            return ListArrival;
        }

        private static Vector3 GetDirection(int DirectionIndex)
        {
            float Angle = DirectionIndex * MathHelper.TwoPi / Directions;
            return new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f);
        }
    }
}
