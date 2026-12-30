using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The edge of a river or a lake across the world, read at steps that follow the detail of its ground: where the water meets the land.
    internal sealed class WaterEdgeLine
    {
        // How far apart the columns of a bank are, in samples of the ground there.
        internal const float ColumnStep = 0.75f;

        // The edge of a lake ends where it starts.
        internal readonly bool IsClosed;
        // 1 when the land is on the right of the way along the edge, and -1 on the left.
        internal readonly float Side;
        // How wide the water is on its side of the edge, in units.
        internal readonly float WaterWidth;
        private readonly List<Vector2> ListPlace;
        private readonly List<Vector2> ListOutward;
        private readonly List<float> ListLevel;
        // How much of a bank the edge can have, from 0 where the water ends for another reason than its land to 1.
        private readonly List<float> ListShare;

        internal WaterEdgeLine(bool IsClosed, float Side, float WaterWidth)
        {
            this.IsClosed = IsClosed;
            this.Side = Side;
            this.WaterWidth = WaterWidth;
            ListPlace = new List<Vector2>();
            ListOutward = new List<Vector2>();
            ListLevel = new List<float>();
            ListShare = new List<float>();
        }

        // Outward points to the land, one unit long.
        internal void Add(Vector2 Place, Vector2 Outward, float Level, float Share)
        {
            ListPlace.Add(Place);
            ListOutward.Add(Outward);
            ListLevel.Add(Level);
            ListShare.Add(Share);
        }

        internal int GetColumnCount()
        {
            return ListPlace.Count;
        }

        internal bool HasColumn(int Column)
        {
            return IsClosed || Column >= 0 && Column < ListPlace.Count;
        }

        internal Vector2 GetPlace(int Column)
        {
            return ListPlace[GetIndex(Column)];
        }

        internal Vector2 GetOutward(int Column)
        {
            return ListOutward[GetIndex(Column)];
        }

        // The level of the water at the edge.
        internal float GetLevel(int Column)
        {
            return ListLevel[GetIndex(Column)];
        }

        internal float GetShare(int Column)
        {
            return ListShare[GetIndex(Column)];
        }

        // The columns go around a closed edge as many times as asked.
        private int GetIndex(int Column)
        {
            if (!IsClosed)
            {
                return Column;
            }

            return (Column % ListPlace.Count + ListPlace.Count) % ListPlace.Count;
        }
    }
}
