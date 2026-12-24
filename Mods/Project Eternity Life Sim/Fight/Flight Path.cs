using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The way of a flight toward a point: straight, and over the ground that rises under the flyer where it could walk over it, as a low hump.
    /// </summary>
    public static class FlightPath
    {
        private const float StepFeet = 1f;

        // Where a flyer that goes from a point to the next one passes. False when something is in the way.
        public static bool GetPassage(PlayerCharacter Flyer, Vector3 From, Vector3 To, out Vector3 Passage)
        {
            PhysicsManager Physics = Flyer.Movement.Physics;
            Passage = To;
            if (Physics.IsTraversalStepClear(Flyer, From, To))
            {
                return true;
            }

            if (!Physics.GetRestingPoint(Flyer, To, out Passage))
            {
                return false;
            }

            ParkourHit Obstacle = Physics.GetGroundTravelHit(Flyer, From, Passage, null);
            return !Obstacle.Hit || Obstacle.Fraction >= .999f;
        }

        // True when the flyer reaches the destination from where it is.
        public static bool IsClear(PlayerCharacter Flyer, Vector3 Destination)
        {
            if (Flyer.Movement.Physics.IsTraversalStepClear(Flyer, Flyer.Position, Destination))
            {
                return true;
            }

            float Steps = MathF.Ceiling(Vector3.Distance(Flyer.Position, Destination) / PracticeMath.ToUnits(StepFeet));
            Vector3 Passage = Flyer.Position;
            for (int S = 1; S <= Steps; S++)
            {
                if (!GetPassage(Flyer, Passage, Vector3.Lerp(Flyer.Position, Destination, S / Steps), out Passage))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
