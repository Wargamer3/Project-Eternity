using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whether the eye is closed to the open: in a dungeon, or in a cave under rock, with no cave mouth in a straight line of sight. The
    // surface's trees, grass, sea and far ground are then left undrawn, as the rock hides them all.
    public static class UndergroundView
    {
        // How far a mouth may lie and still be looked for: 64 meters.
        const float MouthReach = 2048f;
        // How far apart the points along a line of sight are tested, shorter than the thinnest rock between two cuts.
        const float SightStep = 6f;

        public static bool IsEnclosed { get; private set; }
        // Around the halls of a dungeon there is no sky either: only the dark.
        public static bool IsInDungeon { get; private set; }

        // Eye in the world's frame, as the chunks' offsets use it.
        public static void Update(Vector3 Eye)
        {
            IsInDungeon = WorldStream.DungeonPlaces.GetHallsAt(new Vector2(Eye.X, Eye.Z)) != null;
            IsEnclosed = IsInDungeon || (RockCover.IsUnderRockAt(Eye.X, Eye.Z, Eye.Y) && !SeesMouth(Eye));
        }

        public static void Reset()
        {
            IsInDungeon = false;
            IsEnclosed = false;
        }

        static bool SeesMouth(Vector3 Eye)
        {
            List<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return true;
            }

            foreach (MapInfo Chunk in ListMaps)
            {
                if (Chunk == null || Chunk.MapMapContainer == null || Chunk.Kind != GroundKind.Heightmap || Chunk.Heights == null || Chunk.Heights.Excavation == null)
                {
                    continue;
                }

                Vector3 Shift = new Vector3(Chunk.MapMapContainer.OffsetX, 0f, Chunk.MapMapContainer.OffsetY);
                foreach (Vector3 Mouth in Chunk.Heights.Excavation.ListMouth)
                {
                    Vector3 Target = Mouth + Shift;
                    if (Vector3.DistanceSquared(Eye, Target) <= MouthReach * MouthReach && HasLineOfSight(Eye, Target))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static bool HasLineOfSight(Vector3 Eye, Vector3 Target)
        {
            float Length = Vector3.Distance(Eye, Target);
            int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Length / SightStep)));
            MapInfo Chunk = null;
            for (int S = 1; S < Steps; S++)
            {
                Vector3 Point = Vector3.Lerp(Eye, Target, S / (float)Steps);
                if (Chunk == null || ChunkCross.Outside(Chunk, Point.X - Chunk.MapMapContainer.OffsetX, Point.Z - Chunk.MapMapContainer.OffsetY))
                {
                    Chunk = ChunkCross.At(Point.X, Point.Z);
                }

                if (Chunk != null && !RockCover.IsAir(Chunk, Point.X - Chunk.MapMapContainer.OffsetX, Point.Z - Chunk.MapMapContainer.OffsetY, Point.Y))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
