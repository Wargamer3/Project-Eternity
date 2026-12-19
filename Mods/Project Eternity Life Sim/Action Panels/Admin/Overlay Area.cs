using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The part of the world a diagnostic overlay covers: the buildings and loaded chunks within reach of the editor's focus, and the
    // floor it shows.
    sealed class OverlayArea
    {
        public const float Reach = 32f * PracticeMath.UnitsPerMeter;

        // Absolute render coordinates.
        public Vector3 Focus;
        public int Floor;
        // Only the shown floor, as when the editor cuts the floors above it.
        public bool OnlyFloor;
        public readonly List<Structure> ListHouses;
        public readonly List<MapInfo> ListChunks;
        readonly List<Structure> ListOverlapping;

        public OverlayArea()
        {
            ListHouses = new List<Structure>();
            ListChunks = new List<MapInfo>();
            ListOverlapping = new List<Structure>();
        }

        public void Gather(Vector3 Focus, int Floor, bool OnlyFloor)
        {
            this.Focus = Focus;
            this.Floor = Floor;
            this.OnlyFloor = OnlyFloor;
            ListHouses.Clear();
            ListOverlapping.Clear();
            WorldStream.Structures.Overlapping(Focus.X - Reach, Focus.Z - Reach, Focus.X + Reach, Focus.Z + Reach, ListOverlapping);
            foreach (Structure NearHouse in ListOverlapping)
            {
                if (NearHouse.Alive && NearHouse.PiecesLoaded)
                {
                    ListHouses.Add(NearHouse);
                }
            }
            ListChunks.Clear();
            float Size = WorldStream.Slot.ChunkSize;
            foreach (MapInfo LoadedChunk in WorldStream.ByCoord.Values)
            {
                if (!LoadedChunk.BodyReady)
                {
                    continue;
                }
                Vector3 Corner = ChunkOrigin.Shift(LoadedChunk);
                float NearX = Math.Clamp(Focus.X, Corner.X, Corner.X + Size);
                float NearZ = Math.Clamp(Focus.Z, Corner.Z, Corner.Z + Size);
                if (new Vector2(NearX - Focus.X, NearZ - Focus.Z).Length() <= Reach)
                {
                    ListChunks.Add(LoadedChunk);
                }
            }
        }

        // Whether a point in absolute render coordinates is within reach on the ground.
        public bool IsNear(Vector3 RenderPoint)
        {
            return new Vector2(RenderPoint.X - Focus.X, RenderPoint.Z - Focus.Z).Length() <= Reach;
        }

        public bool ShowsFloor(int PieceFloor)
        {
            return !OnlyFloor || PieceFloor == Floor;
        }

        public static Vector3 GetHouseOrigin(Structure House)
        {
            return new Vector3(Convert.ToSingle(House.OriginX), 0f, Convert.ToSingle(House.OriginY));
        }

        // The height storey 0 of the building stands at: its lot's level, or the bottom of a building without a lot.
        public static float GetHouseLevel(Structure House)
        {
            if (House.Lot != null)
            {
                return House.Lot.Level;
            }
            return House.Bounds.Min.Z;
        }
    }
}
