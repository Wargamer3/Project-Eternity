using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a body stands in the whole world, so bodies in different chunks and the world areas compare on the same ground.
    public static class ArenaGround
    {
        public static Vector3 GetWorldPosition(PlayerCharacter Body)
        {
            return GetWorldPosition(Body.SharedMapContex.CurrentMapInfo, Body.Position);
        }

        // The point of the chunk in the world.
        public static Vector3 GetWorldPosition(MapInfo Chunk, Vector3 LocalPosition)
        {
            Vector3 Shift = ChunkOrigin.Shift(Chunk);
            return new Vector3(LocalPosition.X + Shift.X, LocalPosition.Y + Shift.Z, LocalPosition.Z);
        }

        // The chunk under the world point, loaded if needed, and the point on its ground in the chunk's coordinates.
        public static MapInfo GetChunkAt(Vector2 WorldPoint, out Vector3 Feet)
        {
            float ChunkSize = WorldStream.Slot.ChunkSize;
            int ChunkX = (int)Math.Floor(WorldPoint.X / ChunkSize);
            int ChunkZ = (int)Math.Floor(WorldPoint.Y / ChunkSize);
            MapInfo Chunk = WorldStream.ChunkAt(ChunkX, ChunkZ, true);
            Feet = new Vector3(WorldPoint.X - ChunkX * ChunkSize, WorldPoint.Y - ChunkZ * ChunkSize, 1f);
            if (Chunk.Heights != null)
            {
                Feet.Z = HeightField.Stand(Chunk, Feet.X, Feet.Y);
            }

            return Chunk;
        }

        // The world point in the coordinates of the chunk the body stands in.
        public static Vector3 GetLocalPosition(PlayerCharacter Body, Vector3 WorldPosition)
        {
            Vector3 Shift = ChunkOrigin.Shift(Body.SharedMapContex.CurrentMapInfo);
            return new Vector3(WorldPosition.X - Shift.X, WorldPosition.Y - Shift.Z, WorldPosition.Z);
        }
    }
}
