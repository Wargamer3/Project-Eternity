using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A ship that ran aground and broke in two. People walk into its hold through its broken side and where its stern was: only its hull stands in their way.
    public sealed class Shipwreck
    {
        public const string ModelFolder = "Content/Life Sim/Assets/Models/Dungeon Beach/Shipwreck/";
        // The cells it stands on, one row after the other from the bow to the stern, on ground with a margin of open cells all around: # for its hull, its ribs and what is left of its load.
        static readonly string[] ArrayHullRow = new string[]
        {
            ".........................",
            ".........................",
            ".........................",
            ".....#########...........",
            "..######...#.#...######..",
            ".###.............######..",
            ".###.............######..",
            ".###.............######..",
            "..#####.###..#...######..",
            ".....#####.###...######..",
            ".........................",
            ".........................",
            ".........................",
        };

        const int ChestColumn = 4;
        // A lantern still burns in the hold, over the chest, this high.
        const string LanternName = "Hearthvale Hanging Lantern";
        const int LanternColumn = 5;
        const float LanternHeight = 2.75f * PracticeMath.UnitsPerMeter;
        const float LanternReach = 6f * DungeonKit.CellSize;
        const float LanternIntensity = 0.85f;
        static readonly string[] ArrayModelName = new string[] { "Shipwreck", "Ship Ribs" };
        static readonly Vector3 LanternColor = new Vector3(1f, 0.87f, 0.68f);
        // Seen only where a model is missing.
        static readonly Vector3 PlankColor = new Vector3(0.42f, 0.34f, 0.26f);

        public readonly Rectangle Place;
        readonly Point SternWay;
        // From the first row to the last one.
        readonly Point RowWay;

        // Center is the cell in the middle of its place, and the bow points to the side.
        public Shipwreck(Point Center, DungeonSides.Sides BowSide)
        {
            SternWay = DungeonSides.GetOutward(DungeonSides.GetOpposite(BowSide));
            RowWay = new Point(-SternWay.Y, SternWay.X);
            Point Size = new Point(Math.Abs(SternWay.X) * ArrayHullRow[0].Length + Math.Abs(RowWay.X) * ArrayHullRow.Length, Math.Abs(SternWay.Y) * ArrayHullRow[0].Length
                + Math.Abs(RowWay.Y) * ArrayHullRow.Length);
            Place = new Rectangle(Center - Size / new Point(2), Size);
        }

        // The one that stands in the place of an open floor. Null for a place without one.
        public static Shipwreck FindIn(DungeonFloor Floor, int RoomId)
        {
            foreach (DungeonSides.Sides BowSide in Enum.GetValues<DungeonSides.Sides>())
            {
                Shipwreck Ship = new Shipwreck(Floor.Rooms[RoomId].Center, BowSide);
                if (Ship.Place == Floor.Rooms[RoomId] && Ship.StandsOn(Floor, RoomId))
                {
                    return Ship;
                }
            }

            return null;
        }

        public List<Point> GetHullCells()
        {
            List<Point> ListHullCell = new List<Point>();
            for (int R = 0; R < ArrayHullRow.Length; R++)
            {
                for (int C = 0; C < ArrayHullRow[R].Length; C++)
                {
                    if (ArrayHullRow[R][C] == '#')
                    {
                        ListHullCell.Add(GetCell(C, R));
                    }
                }
            }

            return ListHullCell;
        }

        // At the end of the hold, near the bow.
        public Point GetChestCell()
        {
            return GetCell(ChestColumn, ArrayHullRow.Length / 2);
        }

        Point GetCell(int Column, int Row)
        {
            int FromMiddle = Column - ArrayHullRow[0].Length / 2;
            int FromMiddleRow = Row - ArrayHullRow.Length / 2;
            return Place.Center + new Point(SternWay.X * FromMiddle + RowWay.X * FromMiddleRow, SternWay.Y * FromMiddle + RowWay.Y * FromMiddleRow);
        }

        bool StandsOn(DungeonFloor Floor, int RoomId)
        {
            foreach (Point HullCell in GetHullCells())
            {
                DungeonCell WallCell = Floor.At(HullCell.X, HullCell.Y);
                if (WallCell.Walkable() || WallCell.RoomId != RoomId)
                {
                    return false;
                }
            }

            return true;
        }

        // Its models start from the middle of its place, their bow to the left of who sees their front, and stand as deep in the sand as they are to.
        public void Lay(DungeonRoomLayout Room)
        {
            Vector2 Middle = DungeonKit.GetCenter(Place.Center) / PracticeMath.UnitsPerMeter;
            foreach (string ModelName in ArrayModelName)
            {
                string ModelPath = ModelFolder + ModelName + ".glb";
                SurfaceItem Surface = WallCatalog.FittedModel(ModelPath);
                BuildingItem Hull = new BuildingItem();
                Hull.Kind = BuildingKind.Door;
                Hull.FitModel(ModelPath, new Vector3(Middle.X, 0f, Middle.Y), Surface.ModelStart, Surface.ModelStart + Surface.ModelSize, DungeonKit.GetAngle(RowWay.ToVector2()), PlankColor);
                Room.ListBuilding.Add(Hull);
            }

            FurnitureItem Lantern = BuildPlan.MakeFurniture(LanternName, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Lantern.Position = new Vector3(DungeonKit.GetCenter(GetCell(LanternColumn, ArrayHullRow.Length / 2)), LanternHeight);
            Lantern.LightColor = LanternColor;
            Lantern.LightReach = LanternReach;
            Lantern.LightIntensity = LanternIntensity;
            Room.ListFurniture.Add(Lantern);
        }
    }
}
