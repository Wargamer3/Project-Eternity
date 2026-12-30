using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Replaces the rock walls of some chunks with those their ground calls for now. Undo and redo swap the two back and forth.
    internal sealed class CliffEdit : WorldEdit
    {
        // Names the pieces this tool placed, and their lots.
        internal const string PieceName = "Cliff";
        private const float LotSize = 32f;

        private readonly WorldSlot Slot;
        private readonly List<Point> ListCell;
        // The walls to put back at the next switch, one structure for each chunk. A structure with a lot is in the list of the world, so its walls
        // show from far away. One stored in its chunk would only show from beside it.
        private List<Structure> ListWaiting;
        private List<Structure> ListPlaced;
        // The strips of grass to put back at the next switch, for each chunk.
        private readonly Dictionary<Point, List<GroundStrip>> DicGrassByCell;
        private bool Built;

        internal CliffEdit(WorldSlot Slot, List<Point> ListCell)
            : base("Cliffs")
        {
            this.Slot = Slot;
            this.ListCell = ListCell;
            ListWaiting = new List<Structure>();
            ListPlaced = new List<Structure>();
            DicGrassByCell = new Dictionary<Point, List<GroundStrip>>();
        }

        internal int GetPlacedCount()
        {
            int Count = 0;
            foreach (Structure Wall in ListPlaced)
            {
                Count += Wall.Buildings.Count;
            }

            return Count;
        }

        internal bool HasChanged()
        {
            return ListPlaced.Count > 0 || ListWaiting.Count > 0;
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }

            if (!Built)
            {
                List<CliffModel> ListModel = new CliffGenerator(Slot, ListCell).Build();
                ListWaiting = GetWalls(Slot, ListCell);
                foreach (Structure Wall in ListWaiting)
                {
                    TakeAway(Wall);
                }

                PlaceModels(ListModel);
                WorldStream.QueueLotsSave(WorldStream.Lots);
                SwitchGrass();
                Built = true;
                return true;
            }

            List<Structure> ListReturning = ListWaiting;
            foreach (Structure Wall in ListPlaced)
            {
                TakeAway(Wall);
            }

            foreach (Structure Wall in ListReturning)
            {
                WorldStream.Lots.Add(Wall.Lot, WorldStream.ByCoord.Values);
                WorldStream.Structures.ReturnLotHouse(Wall);
            }

            ListWaiting = ListPlaced;
            ListPlaced = ListReturning;
            WorldStream.QueueLotsSave(WorldStream.Lots);
            SwitchGrass();
            return true;
        }

        // The ground of each chunk draws the strips of the walls that stand now.
        private void SwitchGrass()
        {
            foreach (Point Cell in ListCell)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                if (Chunk.Heights == null)
                {
                    continue;
                }

                // The banks of the rivers and the lakes belong to WaterBankEdit.
                List<GroundStrip> ListReplaced = new List<GroundStrip>();
                List<GroundStrip> ListStanding = new List<GroundStrip>(DicGrassByCell[Cell]);
                foreach (GroundStrip Strip in Chunk.Heights.ListStrip)
                {
                    if (Strip.IsFromWall())
                    {
                        ListReplaced.Add(Strip);
                    }
                    else
                    {
                        ListStanding.Add(Strip);
                    }
                }

                if (ListReplaced.Count == 0 && DicGrassByCell[Cell].Count == 0)
                {
                    continue;
                }

                Chunk.Heights.ListStrip = ListStanding;
                DicGrassByCell[Cell] = ListReplaced;
                Chunk.Heights.Rebuild();
                WorldStream.Submit(Chunk);
                WorldStream.QueueChunkSave(Chunk);
                WorldStream.WeldGround(Chunk);
            }
        }

        private static void TakeAway(Structure Wall)
        {
            // Undo gives the same pieces back, so they are read before their file goes.
            StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, Wall);
            WorldStream.Structures.RemoveLotHouse(Wall);
            WorldStream.Lots.Remove(Wall.Lot);
        }

        internal static bool HasWalls(WorldSlot Slot, List<Point> ListCell)
        {
            return GetWalls(Slot, ListCell).Count > 0;
        }

        internal static bool IsWall(Structure Placed)
        {
            return Placed.Alive && Placed.Lot != null && Placed.Lot.Name == PieceName;
        }

        // The walls this tool placed in the chunks before.
        private static List<Structure> GetWalls(WorldSlot Slot, List<Point> ListCell)
        {
            HashSet<Point> SetCell = new HashSet<Point>(ListCell);
            List<Structure> ListWall = new List<Structure>();
            foreach (Structure Placed in WorldStream.Structures.Structures)
            {
                if (IsWall(Placed) && SetCell.Contains(GetCell(Slot, Placed.OriginX, Placed.OriginY)))
                {
                    ListWall.Add(Placed);
                }
            }

            return ListWall;
        }

        private static Point GetCell(WorldSlot Slot, double X, double Z)
        {
            return new Point(Convert.ToInt32(Math.Floor(X / Slot.ChunkSize)), Convert.ToInt32(Math.Floor(Z / Slot.ChunkSize)));
        }

        private void PlaceModels(List<CliffModel> ListModel)
        {
            foreach (Point Cell in ListCell)
            {
                DicGrassByCell[Cell] = new List<GroundStrip>();
            }

            Dictionary<Point, Structure> DicWallByCell = new Dictionary<Point, Structure>();
            foreach (CliffModel Model in ListModel)
            {
                Point Cell = GetCell(Slot, Model.Origin.X, Model.Origin.Z);
                if (!DicWallByCell.TryGetValue(Cell, out Structure Wall))
                {
                    Wall = WorldStream.Structures.Create(CreateLot(Model), WorldStream.ChunkAt(Cell.X, Cell.Y, true));
                    Wall.Name = PieceName;
                    DicWallByCell.Add(Cell, Wall);
                    ListPlaced.Add(Wall);
                }

                WorldStream.Structures.Add(Wall, CreatePiece(Model, Wall));
                foreach (KeyValuePair<Point, List<GroundStrip>> GrassEntry in Model.DicGrassByCell)
                {
                    // The ground of a chunk that is not being faced again keeps the grass of its own walls.
                    if (DicGrassByCell.ContainsKey(GrassEntry.Key))
                    {
                        DicGrassByCell[GrassEntry.Key].AddRange(GrassEntry.Value);
                    }
                }
            }
        }

        // It covers nothing to walk on: the walls belong to nobody.
        private static BuildingZone CreateLot(CliffModel Model)
        {
            double HalfSize = LotSize * 0.5;
            BuildingZone Lot = BuildingZone.Box(Model.Origin.X - HalfSize, Model.Origin.Z - HalfSize, Model.Origin.X + HalfSize, Model.Origin.Z + HalfSize);
            Lot.Name = PieceName;
            Lot.Public = true;
            Lot.Level = Model.Origin.Y;
            Lot.SetDoor(Model.Origin.X, Model.Origin.Z, Model.Origin.Y);
            WorldStream.Lots.Add(Lot, WorldStream.ByCoord.Values);
            return Lot;
        }

        private static BuildingItem CreatePiece(CliffModel Model, Structure Wall)
        {
            Vector3 Middle = (Model.Bounds.Min + Model.Bounds.Max) * 0.5f * PracticeMath.UnitsPerMeter;
            BuildingItem Piece = new BuildingItem();
            Piece.Kind = BuildingKind.Railing;
            Piece.Interaction = PieceName;
            Piece.FitModel(Model.ModelPath, Vector3.Zero, Model.Bounds.Min, Model.Bounds.Max, 0f, new Vector3(0.45f, 0.36f, 0.24f));
            Piece.Position = new Vector3(Convert.ToSingle(Model.Origin.X + Middle.X - Wall.OriginX), Convert.ToSingle(Model.Origin.Z + Middle.Z - Wall.OriginY),
                Model.Bounds.Min.Y * PracticeMath.UnitsPerMeter);
            return Piece;
        }
    }
}
