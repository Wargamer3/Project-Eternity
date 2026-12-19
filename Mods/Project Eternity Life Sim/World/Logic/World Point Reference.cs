using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A setting that names a walkable spot: its chunk, the chunk-local navigation position and the floor. The world editor sets it
    // by clicking the ground or a building floor.
    public sealed class WorldPointReference
    {
        public const string NoPointText = "(no point)";

        public readonly bool HasPoint;
        public readonly int ChunkX;
        public readonly int ChunkZ;
        public readonly Vector3 Position;
        public readonly int Floor;

        public WorldPointReference()
        {
            HasPoint = false;
            ChunkX = 0;
            ChunkZ = 0;
            Position = Vector3.Zero;
            Floor = 0;
        }

        public WorldPointReference(int ChunkX, int ChunkZ, Vector3 Position, int Floor)
        {
            HasPoint = true;
            this.ChunkX = ChunkX;
            this.ChunkZ = ChunkZ;
            this.Position = Position;
            this.Floor = Floor;
        }

        public WorldPointReference(BinaryReader BR)
        {
            HasPoint = BR.ReadBoolean();
            ChunkX = BR.ReadInt32();
            ChunkZ = BR.ReadInt32();
            Position = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            Floor = BR.ReadInt32();
        }

        internal static WorldPointReference From(ChunkSurfaceHit Hit)
        {
            Vector3 Position = CursorGround.From(Hit.LocalPosition);
            return new WorldPointReference(Hit.Chunk.ChunkX, Hit.Chunk.ChunkZ, Position, ActionPanelLifeCursor.FloorUnder(Hit.Chunk, Position));
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(HasPoint);
            BW.Write(ChunkX);
            BW.Write(ChunkZ);
            BW.Write(Position.X);
            BW.Write(Position.Y);
            BW.Write(Position.Z);
            BW.Write(Floor);
        }

        // The chunk of the point when it is loaded, or null.
        public MapInfo GetLoadedChunk()
        {
            MapInfo Chunk;
            if (!HasPoint || !WorldStream.ByCoord.TryGetValue(WorldStream.Key(ChunkX, ChunkZ), out Chunk))
            {
                return null;
            }
            return Chunk;
        }

        // Whether the floor the point was picked on is still under it, such as after a building was moved or removed. Loads the
        // point's chunk when it is not loaded.
        public bool HasSameFloor()
        {
            MapInfo Chunk = WorldStream.ChunkAt(ChunkX, ChunkZ, true);
            return Chunk != null && ActionPanelLifeCursor.FloorUnder(Chunk, Position) == Floor;
        }

        // The point's world ground coordinates, for the settings text.
        public Vector2 GetWorldPoint()
        {
            return new Vector2(ChunkX * WorldStream.Slot.ChunkSize + Position.X, ChunkZ * WorldStream.Slot.ChunkSize + Position.Y);
        }

        public override string ToString()
        {
            if (!HasPoint)
            {
                return NoPointText;
            }
            Vector2 WorldPoint = GetWorldPoint();
            return "Point at " + System.Math.Round(WorldPoint.X) + ", " + System.Math.Round(WorldPoint.Y) + ", floor " + Floor;
        }
    }
}
