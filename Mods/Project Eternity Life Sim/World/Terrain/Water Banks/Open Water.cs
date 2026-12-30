using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the river or the lake a new water opens onto: the closest one that no ground separates from it.
    internal static class OpenWater
    {
        // How far apart the ground between the two waters is looked at, in samples.
        private const float LookStep = 0.5f;

        // Place is where the new water is set and Reach how far it goes from there, 0 for a single point of a river. Returns whether there is one.
        internal static bool Find(WorldSlot Slot, Vector2 Place, float Reach, out float Level, out WaterLook Look)
        {
            Level = 0f;
            Look = WaterLook.Tropical;
            float Nearest = float.MaxValue;
            for (int CellZ = GetCell(Place.Y - Reach, Slot); CellZ <= GetCell(Place.Y + Reach, Slot); CellZ++)
            {
                for (int CellX = GetCell(Place.X - Reach, Slot); CellX <= GetCell(Place.X + Reach, Slot); CellX++)
                {
                    if (!Slot.Holds(CellX, CellZ))
                    {
                        continue;
                    }

                    foreach (WaterVolume Water in WorldStream.ChunkAt(CellX, CellZ, true).Water)
                    {
                        if (Water.Course == null && Water.Kind != WaterKind.Basin)
                        {
                            continue;
                        }

                        Vector3 Middle = GetNearestMiddle(Water, Place - new Vector2(CellX, CellZ) * Slot.ChunkSize);
                        Vector2 Target = new Vector2(Middle.X, Middle.Y) + new Vector2(CellX, CellZ) * Slot.ChunkSize;
                        float Distance = Vector2.Distance(Place, Target) - Math.Max(Water.Radius, Water.Width * 0.5f);
                        if (Distance < Nearest && Distance < Reach && IsOpen(Slot, Place, Target, Middle.Z, Distance))
                        {
                            Nearest = Distance;
                            Level = Middle.Z;
                            Look = Water.Look;
                        }
                    }
                }
            }

            return Nearest < float.MaxValue;
        }

        private static int GetCell(float Place, WorldSlot Slot)
        {
            return Convert.ToInt32(MathF.Floor(Place / Slot.ChunkSize));
        }

        // The middle of a lake, or the closest place on the middle of a river, with its level.
        private static Vector3 GetNearestMiddle(WaterVolume Water, Vector2 Local)
        {
            if (Water.Course == null)
            {
                return Water.Start;
            }

            Vector3 Nearest = Water.Course.ListSamples[0];
            foreach (Vector3 Middle in Water.Course.ListSamples)
            {
                if (Vector2.DistanceSquared(new Vector2(Middle.X, Middle.Y), Local) < Vector2.DistanceSquared(new Vector2(Nearest.X, Nearest.Y), Local))
                {
                    Nearest = Middle;
                }
            }

            return Nearest;
        }

        // Whether the ground stays under the level of the water, from a place up to that water.
        private static bool IsOpen(WorldSlot Slot, Vector2 Place, Vector2 Target, float Level, float Distance)
        {
            float Length = Math.Max(0f, Distance);
            Vector2 Way = Vector2.Zero;
            if (Length > 0f)
            {
                Way = Vector2.Normalize(Target - Place);
            }

            float Walked = 0f;
            while (true)
            {
                Vector2 Step = Place + Way * Walked;
                Point Cell = new Point(GetCell(Step.X, Slot), GetCell(Step.Y, Slot));
                if (!Slot.Holds(Cell.X, Cell.Y))
                {
                    return false;
                }

                HeightField Field = WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights;
                if (Field == null || !Field.Sample(Step.X - Cell.X * Slot.ChunkSize, Step.Y - Cell.Y * Slot.ChunkSize, out float Height, out _, out _) || Height >= Level)
                {
                    return false;
                }

                if (Walked >= Length)
                {
                    return true;
                }

                Walked = Math.Min(Length, Walked + Field.Spacing * LookStep);
            }
        }
    }
}
