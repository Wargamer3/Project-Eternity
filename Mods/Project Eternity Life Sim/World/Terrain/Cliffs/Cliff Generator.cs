using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Builds the rock walls of the steep banks painted as rock in some chunks, and writes them as models. The ground and its paint are all it
    // needs, so the walls follow the terrain brushes.
    internal sealed class CliffGenerator
    {
        private const int LevelCount = 3;
        // A model holds the walls of a square this wide, in units.
        private const float ModelSpan = 2048f;
        // A wall is cut every this many columns, and between two chunks. The pieces overlap a little, so nothing shows between them.
        private const int PieceColumns = 96;
        private const int OverlapColumns = 4;
        // How many columns on each side of one tell which chunk it goes with.
        private const int ChunkColumns = 24;
        private static readonly int[] ArrayColumnStep = new int[] { 1, 2, 4 };

        private readonly WorldSlot Slot;
        private readonly HashSet<Point> SetCell;
        private readonly CliffGround Ground;
        private readonly Dictionary<Point, List<CliffPiece>> DicPieceByModel;

        internal CliffGenerator(WorldSlot Slot, ICollection<Point> ListCell)
        {
            this.Slot = Slot;
            SetCell = new HashSet<Point>(ListCell);
            Ground = new CliffGround(Slot, ListCell);
            DicPieceByModel = new Dictionary<Point, List<CliffPiece>>();
        }

        internal List<CliffModel> Build()
        {
            List<BoundingBox> ListWalkway = CliffWalkways.Get(Slot, Ground.Low, Ground.High);
            foreach (CliffLine Bank in new CliffLineFinder(Ground).Find())
            {
                CliffSurface[] ArraySurface = new CliffSurface[LevelCount];
                ArraySurface[0] = new CliffSurface(Bank, Ground, ListWalkway);
                for (int L = 1; L < LevelCount; L++)
                {
                    ArraySurface[L] = new CliffSurface(ArraySurface[0], L, ArrayColumnStep[L]);
                }

                CutWall(Bank, ArraySurface);
            }

            List<CliffModel> ListModel = new List<CliffModel>();
            foreach (KeyValuePair<Point, List<CliffPiece>> ModelEntry in DicPieceByModel)
            {
                ListModel.Add(WriteModel(ModelEntry.Key, ModelEntry.Value));
            }

            return ListModel;
        }

        // Gives each piece of the wall to the model of the square its middle stands in, when its chunk is one of those being built. A piece stays in one
        // chunk, so the ground of that chunk draws its grass.
        private void CutWall(CliffLine Bank, CliffSurface[] ArraySurface)
        {
            int First = 0;
            while (First < Bank.Count - 1)
            {
                Point Chunk = GetMainChunk(Bank, First);
                int End = First + 1;
                while (End < Bank.Count - 1 && End - First < PieceColumns && GetMainChunk(Bank, End) == Chunk)
                {
                    End++;
                }

                if (SetCell.Contains(Chunk))
                {
                    AddPiece(new CliffPiece(Bank, ArraySurface, First, Math.Min(Bank.Count - 1, End + OverlapColumns), End), Bank, (First + End - 1) / 2, Chunk);
                }

                First = End;
            }
        }

        // The chunk most of the wall around a column stands in. A wall that runs along the edge of a chunk crosses it many times, and is not cut there.
        private Point GetMainChunk(CliffLine Bank, int Column)
        {
            Dictionary<Point, int> DicCountByChunk = new Dictionary<Point, int>();
            Point MainChunk = Point.Zero;
            int HighestCount = 0;
            for (int C = Math.Max(0, Column - ChunkColumns); C <= Math.Min(Bank.Count - 1, Column + ChunkColumns); C++)
            {
                Point Chunk = new Point(GetSquare(Bank.ArrayX[C], Slot.ChunkSize), GetSquare(Bank.ArrayZ[C], Slot.ChunkSize));
                DicCountByChunk.TryGetValue(Chunk, out int Count);
                DicCountByChunk[Chunk] = Count + 1;
                if (Count + 1 > HighestCount)
                {
                    HighestCount = Count + 1;
                    MainChunk = Chunk;
                }
            }

            return MainChunk;
        }

        private void AddPiece(CliffPiece Piece, CliffLine Bank, int Middle, Point Chunk)
        {
            int SquaresPerChunk = Convert.ToInt32(Slot.ChunkSize / ModelSpan);
            Point Square = new Point(Math.Clamp(GetSquare(Bank.ArrayX[Middle], ModelSpan), Chunk.X * SquaresPerChunk, (Chunk.X + 1) * SquaresPerChunk - 1),
                Math.Clamp(GetSquare(Bank.ArrayZ[Middle], ModelSpan), Chunk.Y * SquaresPerChunk, (Chunk.Y + 1) * SquaresPerChunk - 1));
            if (!DicPieceByModel.ContainsKey(Square))
            {
                DicPieceByModel.Add(Square, new List<CliffPiece>());
            }

            DicPieceByModel[Square].Add(Piece);
        }

        private static int GetSquare(float Place, float Span)
        {
            return Convert.ToInt32(MathF.Floor(Place / Span));
        }

        private CliffModel WriteModel(Point Square, List<CliffPiece> ListPiece)
        {
            Vector3 Origin = new Vector3((Square.X + 0.5f) * ModelSpan, 0f, (Square.Y + 0.5f) * ModelSpan);
            List<List<CliffMesh>> ListLevel = new List<List<CliffMesh>>();
            for (int L = 0; L < LevelCount; L++)
            {
                CliffMesh Rock = new CliffMesh(CliffMesh.Materials.Rock);
                CliffMesh Border = new CliffMesh(CliffMesh.Materials.Border);
                foreach (CliffPiece Piece in ListPiece)
                {
                    CliffSurface Surface = Piece.ArraySurface[L];
                    Rock.AddWall(Surface, Piece.FirstColumn, Piece.LastColumn, ArrayColumnStep[L], Origin);
                    Border.AddWall(Surface, Piece.FirstColumn, Piece.LastColumn, ArrayColumnStep[L], Origin);
                    Piece.AddStones(Rock, Ground, Origin, L);
                }

                ListLevel.Add(new List<CliffMesh> { Rock, Border });
            }

            BoundingBox Bounds = GetBounds(ListLevel[0]);
            string ModelPath = CliffModelFolder.GetModelPath(Slot, "Cliff " + Square.X + " " + Square.Y + " " + GetMark(ListLevel) + ".glb");
            string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ModelPath);
            if (!File.Exists(FilePath))
            {
                new CliffGlbWriter().Save(FilePath, ListLevel);
            }

            PieceModel.AddFile(ModelPath);
            return new CliffModel(ModelPath, Origin, Bounds, GetGrass(Origin, ListPiece));
        }

        // The grass of the pieces, for the ground of the chunk they stand in and for the grounds beside it their walls reach.
        private Dictionary<Point, List<GroundStrip>> GetGrass(Vector3 Origin, List<CliffPiece> ListPiece)
        {
            Point Cell = new Point(GetSquare(Origin.X, Slot.ChunkSize), GetSquare(Origin.Z, Slot.ChunkSize));
            Dictionary<Point, List<GroundStrip>> DicGrassByCell = new Dictionary<Point, List<GroundStrip>>();
            DicGrassByCell.Add(Cell, new List<GroundStrip>());
            foreach (CliffPiece Piece in ListPiece)
            {
                GroundStrip Grass = Piece.ArraySurface[0].GetGrass(Piece.FirstColumn, Piece.LastColumn, new Vector3(Cell.X * Slot.ChunkSize, 0f, Cell.Y * Slot.ChunkSize));
                DicGrassByCell[Cell].Add(Grass);
                for (int N = 0; N < 9; N++)
                {
                    int StepX = N % 3 - 1;
                    int StepZ = N / 3 - 1;
                    if ((StepX != 0 || StepZ != 0) && Grass.Reaches(StepX, StepZ, Slot.ChunkSize))
                    {
                        Point NearbyCell = new Point(Cell.X + StepX, Cell.Y + StepZ);
                        if (!DicGrassByCell.ContainsKey(NearbyCell))
                        {
                            DicGrassByCell.Add(NearbyCell, new List<GroundStrip>());
                        }

                        DicGrassByCell[NearbyCell].Add(Grass.CreateCover(new Vector3(-StepX * Slot.ChunkSize, 0f, -StepZ * Slot.ChunkSize)));
                    }
                }
            }

            return DicGrassByCell;
        }

        // A short mark of the shape, so a changed wall gets a file of its own and undo still finds the one before.
        private static string GetMark(List<List<CliffMesh>> ListLevel)
        {
            MemoryStream Shape = new MemoryStream();
            using (BinaryWriter Output = new BinaryWriter(Shape))
            {
                foreach (List<CliffMesh> ListMesh in ListLevel)
                {
                    foreach (CliffMesh Mesh in ListMesh)
                    {
                        for (int P = 0; P < Mesh.ListPosition.Count; P++)
                        {
                            Output.Write(Mesh.ListPosition[P].X);
                            Output.Write(Mesh.ListPosition[P].Y);
                            Output.Write(Mesh.ListPosition[P].Z);
                            Output.Write(Mesh.ListColor[P].X);
                            Output.Write(Mesh.ListColor[P].Y);
                        }
                    }
                }

                Output.Flush();
                return Convert.ToHexString(SHA256.HashData(Shape.ToArray())).Substring(0, 8);
            }
        }

        private static BoundingBox GetBounds(List<CliffMesh> ListMesh)
        {
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            foreach (CliffMesh Mesh in ListMesh)
            {
                foreach (Vector3 Position in Mesh.ListPosition)
                {
                    Lowest = Vector3.Min(Lowest, Position);
                    Highest = Vector3.Max(Highest, Position);
                }
            }

            return new BoundingBox(Lowest, Highest);
        }
    }
}
