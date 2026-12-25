using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The roads that leave a square by each of its sides, for the squares where they are not all open.
    /// </summary>
    public class SquareRoads
    {
        public enum Roads : byte { Open, Closed, OverGap }

        private const int StepsOverGap = 2;

        //Down, right, up, left: a direction divided by 90 gives its side.
        private static readonly Point[] ArrayStepBySide = new Point[] { new Point(0, 1), new Point(1, 0), new Point(0, -1), new Point(-1, 0) };

        public readonly Point GridPosition;
        public readonly int LayerIndex;
        private readonly Roads[] ArrayRoadBySide;

        public SquareRoads(Point GridPosition, int LayerIndex)
        {
            this.GridPosition = GridPosition;
            this.LayerIndex = LayerIndex;
            ArrayRoadBySide = new Roads[ArrayStepBySide.Length];
        }

        public SquareRoads(BinaryReader BR)
        {
            GridPosition = new Point(BR.ReadInt32(), BR.ReadInt32());
            LayerIndex = BR.ReadInt32();
            ArrayRoadBySide = new Roads[ArrayStepBySide.Length];
            for (int S = 0; S < ArrayRoadBySide.Length; S++)
            {
                ArrayRoadBySide[S] = (Roads)BR.ReadByte();
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(GridPosition.X);
            BW.Write(GridPosition.Y);
            BW.Write(LayerIndex);
            foreach (Roads SavedRoad in ArrayRoadBySide)
            {
                BW.Write(Convert.ToByte(SavedRoad));
            }
        }

        public Roads GetRoad(float Direction)
        {
            return ArrayRoadBySide[GetSide(Direction)];
        }

        public void SetRoad(float Direction, Roads Road)
        {
            ArrayRoadBySide[GetSide(Direction)] = Road;
        }

        public bool AreAllOpen()
        {
            foreach (Roads SideRoad in ArrayRoadBySide)
            {
                if (SideRoad != Roads.Open)
                {
                    return false;
                }
            }

            return true;
        }

        public bool LeadTo(Point OtherGridPosition)
        {
            for (int S = 0; S < ArrayRoadBySide.Length; S++)
            {
                if (ArrayRoadBySide[S] != Roads.Closed && GetDestination(S) == OtherGridPosition)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Changes the squares around this one, sorted by direction, into the ones a piece can walk to.
        /// </summary>
        public void ChangeNextTerrains(SorcererStreetMap Map, Dictionary<float, TerrainSorcererStreet> DicNextTerrain)
        {
            for (int S = 0; S < ArrayRoadBySide.Length; S++)
            {
                float Direction = S * 90f;
                if (ArrayRoadBySide[S] == Roads.Closed)
                {
                    DicNextTerrain.Remove(Direction);
                }
                else if (ArrayRoadBySide[S] == Roads.OverGap)
                {
                    Point Destination = GetDestination(S);
                    DicNextTerrain[Direction] = Map.LayerManager.ListLayer[LayerIndex].ArrayTerrain[Destination.X, Destination.Y];
                }
            }
        }

        private Point GetDestination(int Side)
        {
            int StepCount = 1;
            if (ArrayRoadBySide[Side] == Roads.OverGap)
            {
                StepCount = StepsOverGap;
            }

            return new Point(GridPosition.X + ArrayStepBySide[Side].X * StepCount, GridPosition.Y + ArrayStepBySide[Side].Y * StepCount);
        }

        private static int GetSide(float Direction)
        {
            return Convert.ToInt32(Direction / 90);
        }
    }
}
