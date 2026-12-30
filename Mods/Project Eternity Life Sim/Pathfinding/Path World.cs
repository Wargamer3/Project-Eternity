using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The ground routes are looked for on: the loaded world, or one chunk apart from it, as a practice field.
    /// </summary>
    public sealed class PathWorld
    {
        // Null for the loaded world.
        public readonly MapInfo ApartChunk;
        // The one chunk apart from the world. Empty for the loaded world.
        private readonly List<MapInfo> ListApartChunk;

        public PathWorld()
        {
            ListApartChunk = new List<MapInfo>();
        }

        public PathWorld(MapInfo ApartChunk)
        {
            this.ApartChunk = ApartChunk;
            ListApartChunk = new List<MapInfo>();
            ListApartChunk.Add(ApartChunk);
        }

        public IList<MapInfo> GetChunks()
        {
            if (ApartChunk != null || ChunkCross.Maps == null)
            {
                return ListApartChunk;
            }

            return ChunkCross.Maps;
        }

        // Null where nothing is loaded.
        public MapInfo GetChunkAt(float WorldX, float WorldY)
        {
            if (ApartChunk == null)
            {
                return ChunkCross.At(WorldX, WorldY);
            }

            Vector2 Local = new Vector2(WorldX, WorldY) - StructureWorld.OriginOf(ApartChunk);
            Vector2 Span = GetSpan(ApartChunk);
            if (Local.X >= 0f && Local.Y >= 0f && Local.X <= Span.X && Local.Y <= Span.Y)
            {
                return ApartChunk;
            }

            return null;
        }

        // Whether someone can walk on the land of the chunk. A map of tiles has no land.
        public static bool HasLand(MapInfo Chunk)
        {
            return Chunk != null && Chunk.Kind != GroundKind.Grid && Chunk.Heights != null && Chunk.Heights.Heights != null && Chunk.Heights.Spacing > .01f && Chunk.Heights.SamplesX >= 2
                && Chunk.Heights.SamplesZ >= 2;
        }

        public static Vector2 GetSpan(MapInfo Chunk)
        {
            return new Vector2((Chunk.Heights.SamplesX - 1) * Chunk.Heights.Spacing, (Chunk.Heights.SamplesZ - 1) * Chunk.Heights.Spacing);
        }
    }
}
