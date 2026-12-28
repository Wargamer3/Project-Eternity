using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a creature that runs away in the open goes next: away from all its foes, on ground a body can walk to in a straight line.
    public static class OpenRefuge
    {
        private const float RunMeters = 18f;
        // It chooses its next refuge this far from the last one.
        public const float ReachedMeters = 6f;
        // How far a way can turn from straight away, on each side, and in how many steps.
        private const float TurnDegrees = 25f;
        private const int TurnCount = 4;

        // Refuge: in the world. False when it is surrounded by walls, cliffs or water.
        public static bool Find(PlayerCharacter Runaway, List<PlayerCharacter> ListFoe, out Vector3 Refuge)
        {
            Vector3 RunawayPoint = ArenaGround.GetWorldPosition(Runaway);
            Refuge = RunawayPoint;
            Vector3 Away = Vector3.Zero;
            foreach (PlayerCharacter Foe in ListFoe)
            {
                Vector3 FromFoe = RunawayPoint - ArenaGround.GetWorldPosition(Foe);
                FromFoe.Z = 0f;
                // The closest ones count the most.
                Away += FromFoe / Math.Max(1f, FromFoe.LengthSquared());
            }

            float Heading = MathF.Atan2(Away.Y, Away.X);
            if (IsOpen(Runaway, RunawayPoint, Heading, out Refuge))
            {
                return true;
            }

            for (int T = 1; T <= TurnCount; T++)
            {
                float Turn = T * MathHelper.ToRadians(TurnDegrees);
                if (IsOpen(Runaway, RunawayPoint, Heading + Turn, out Refuge) || IsOpen(Runaway, RunawayPoint, Heading - Turn, out Refuge))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsOpen(PlayerCharacter Runaway, Vector3 RunawayPoint, float Heading, out Vector3 Refuge)
        {
            Refuge = RunawayPoint;
            Vector3 Run = new Vector3(MathF.Cos(Heading), MathF.Sin(Heading), 0f) * RunMeters * PracticeMath.UnitsPerMeter;
            List<Vector3> ListGroundPoint = OpenGround.GetDryPoints(Runaway, RunawayPoint, RunawayPoint + Run);
            if (ListGroundPoint.Count == 0)
            {
                return false;
            }

            Refuge = ListGroundPoint[ListGroundPoint.Count - 1];
            return true;
        }
    }
}
