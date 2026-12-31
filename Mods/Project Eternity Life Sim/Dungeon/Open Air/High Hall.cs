using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The greatest hall of the city that broke into islands: one vault still whole over its statue, and one that lost its far half. Only its legs and what fell stand in people's way.
    public sealed class HighHall
    {
        public const string ModelFolder = "Content/Life Sim/Assets/Models/Dungeon Sky/High Hall/";
        // The cells it stands on, one row after the other from behind the statue to the broken end: # for its legs, its statue and the stones that fell.
        static readonly string[] ArrayStoneRow = new string[]
        {
            "...........",
            "...........",
            "..#.###.#..",
            "....###....",
            "....###....",
            "...........",
            "...........",
            "...........",
            "..#.....#..",
            "..#.....#..",
            "...........",
            "...........",
            ".....###...",
            "..##.###...",
            "..##.......",
            "..#.....#..",
            "...........",
        };

        // The middle of the whole vault, where its chest stands.
        const int VaultRow = 5;
        static readonly string[] ArrayModelName = new string[] { "High Hall", "High Hall Ground" };
        // Seen only where a model is missing.
        static readonly Vector3 StoneColor = new Vector3(0.7f, 0.68f, 0.62f);

        public readonly Rectangle Place;
        // From the statue to the broken end.
        readonly Point RowWay;
        // From the first column to the last one.
        readonly Point ColumnWay;

        // Center is the cell in the middle of its place, and the broken end is on the side.
        public HighHall(Point Center, DungeonSides.Sides BrokenSide)
        {
            RowWay = DungeonSides.GetOutward(BrokenSide);
            ColumnWay = new Point(RowWay.Y, -RowWay.X);
            Point Size = new Point(Math.Abs(ColumnWay.X) * ArrayStoneRow[0].Length + Math.Abs(RowWay.X) * ArrayStoneRow.Length, Math.Abs(ColumnWay.Y) * ArrayStoneRow[0].Length
                + Math.Abs(RowWay.Y) * ArrayStoneRow.Length);
            Place = new Rectangle(Center - Size / new Point(2), Size);
        }

        // The one that stands in the place of an open floor. Null for a place without one.
        public static HighHall FindIn(DungeonFloor Floor, int RoomId)
        {
            foreach (DungeonSides.Sides BrokenSide in Enum.GetValues<DungeonSides.Sides>())
            {
                HighHall Hall = new HighHall(Floor.Rooms[RoomId].Center, BrokenSide);
                if (Hall.Place == Floor.Rooms[RoomId] && Hall.StandsOn(Floor, RoomId))
                {
                    return Hall;
                }
            }

            return null;
        }

        public List<Point> GetStoneCells()
        {
            List<Point> ListStoneCell = new List<Point>();
            for (int R = 0; R < ArrayStoneRow.Length; R++)
            {
                for (int C = 0; C < ArrayStoneRow[R].Length; C++)
                {
                    if (ArrayStoneRow[R][C] == '#')
                    {
                        ListStoneCell.Add(GetCell(C, R));
                    }
                }
            }

            return ListStoneCell;
        }

        // Before the statue.
        public Point GetChestCell()
        {
            return GetCell(ArrayStoneRow[0].Length / 2, VaultRow);
        }

        Point GetCell(int Column, int Row)
        {
            int FromMiddle = Column - ArrayStoneRow[0].Length / 2;
            int FromMiddleRow = Row - ArrayStoneRow.Length / 2;
            return Place.Center + new Point(ColumnWay.X * FromMiddle + RowWay.X * FromMiddleRow, ColumnWay.Y * FromMiddle + RowWay.Y * FromMiddleRow);
        }

        bool StandsOn(DungeonFloor Floor, int RoomId)
        {
            foreach (Point StoneCell in GetStoneCells())
            {
                DungeonCell WallCell = Floor.At(StoneCell.X, StoneCell.Y);
                if (WallCell.Walkable() || WallCell.RoomId != RoomId)
                {
                    return false;
                }
            }

            return true;
        }

        // Its models start from the middle of the whole vault, and look toward the broken end.
        public void Lay(DungeonRoomLayout Room)
        {
            Vector2 Middle = DungeonKit.GetCenter(GetChestCell()) / PracticeMath.UnitsPerMeter;
            foreach (string ModelName in ArrayModelName)
            {
                string ModelPath = ModelFolder + ModelName + ".glb";
                SurfaceItem Surface = WallCatalog.FittedModel(ModelPath);
                BuildingItem Stones = new BuildingItem();
                Stones.Kind = BuildingKind.Door;
                Stones.FitModel(ModelPath, new Vector3(Middle.X, 0f, Middle.Y), Surface.ModelStart, Surface.ModelStart + Surface.ModelSize, DungeonKit.GetAngle(RowWay.ToVector2()), StoneColor);
                Room.ListBuilding.Add(Stones);
            }
        }
    }
}
