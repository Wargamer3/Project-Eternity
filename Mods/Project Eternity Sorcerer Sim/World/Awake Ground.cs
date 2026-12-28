using System;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The part of the world that lives around the players. Nobody walks in the rest of it.
    /// </summary>
    public static class AwakeGround
    {
        // Null where the world sleeps.
        public static MapInfo GetChunkAt(NavMapGameManager MapManager, Vector2 Place)
        {
            int ChunkX = Convert.ToInt32(MathF.Floor(Place.X / WorldStream.Slot.ChunkSize));
            int ChunkZ = Convert.ToInt32(MathF.Floor(Place.Y / WorldStream.Slot.ChunkSize));
            foreach (MapInfo AwakeChunk in MapManager.UpdatedMaps)
            {
                if (AwakeChunk.ChunkX == ChunkX && AwakeChunk.ChunkZ == ChunkZ && AwakeChunk.Heights != null)
                {
                    return AwakeChunk;
                }
            }

            return null;
        }
    }
}
