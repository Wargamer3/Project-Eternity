using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The ground under a straight walk, felt with the physics of the world. For steps chosen on the spot in the open, where a route through a whole city would take too long to find.
    /// </summary>
    public static class OpenGround
    {
        // The ground can rise or fall by a step of a stair over this length.
        public const float StepLength = 0.5f * PracticeMath.UnitsPerMeter;

        // The points of the walk, step by step, in the world. Empty when a wall, a hole or a high step is in the way.
        public static List<Vector3> GetPoints(PlayerCharacter Walker, Vector3 From, Vector3 To)
        {
            List<Vector3> ListGroundPoint = new List<Vector3>();
            if (!Walker.Movement.PhysicsDriven)
            {
                return ListGroundPoint;
            }

            Vector3 Walk = To - From;
            Walk.Z = 0f;
            int StepCount = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Walk.Length() / StepLength)));
            Vector3 GroundPoint = From;
            for (int S = 0; S < StepCount; S++)
            {
                GroundPoint += Walk / StepCount;
                Vector3 RestingPoint;
                if (!Walker.Movement.Physics.GetRestingPoint(Walker, ArenaGround.GetLocalPosition(Walker, GroundPoint), out RestingPoint))
                {
                    ListGroundPoint.Clear();
                    return ListGroundPoint;
                }

                GroundPoint = ArenaGround.GetWorldPosition(Walker.SharedMapContex.CurrentMapInfo, RestingPoint);
                ListGroundPoint.Add(GroundPoint);
            }

            return ListGroundPoint;
        }

        // The same, for one that stays out of the water.
        public static List<Vector3> GetDryPoints(PlayerCharacter Walker, Vector3 From, Vector3 To)
        {
            List<Vector3> ListGroundPoint = GetPoints(Walker, From, To);
            foreach (Vector3 GroundPoint in ListGroundPoint)
            {
                if (IsUnderWater(Walker.SharedMapContex.CurrentMapInfo, ArenaGround.GetLocalPosition(Walker, GroundPoint)))
                {
                    ListGroundPoint.Clear();
                    return ListGroundPoint;
                }
            }

            return ListGroundPoint;
        }

        // LocalPoint: on the ground, in the coordinates of the chunk.
        public static bool IsUnderWater(MapInfo Chunk, Vector3 LocalPoint)
        {
            foreach (WaterVolume ChunkWater in Chunk.Water)
            {
                float Surface;
                Vector2 Flow;
                if (ChunkWater.Footprint(LocalPoint.X, LocalPoint.Y, out Surface, out Flow) && Surface > LocalPoint.Z)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
