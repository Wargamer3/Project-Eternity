using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ModelBlocks
    {
        internal static readonly string[] Tools;
        internal FurnitureItem Furniture;
        internal BuildingItem Building;
        internal bool Copying;

        static ModelBlocks()
        {
            Tools = new string[] { "Select", ModelFaceDrag.ToolName, "Small cube", "Step", "Long box", "Tall box", "Wall", "Floor", "Flimsy floor", "Flimsy wall", "Add box", "Clip wedge", "Subtract" };
        }

        internal static string Name(FurnitureItem Furniture, BuildingItem Building)
        {
            if (Furniture != null && string.IsNullOrEmpty(Furniture.Model) && string.IsNullOrEmpty(Furniture.Interaction) && (Furniture.Brushes == null || Furniture.Brushes.Count == 0))
            {
                switch (Furniture.Kind)
                {
                    case BoxKind.SmallCube:
                        return "Small cube";

                    case BoxKind.Step:
                        return "Step";

                    case BoxKind.Long:
                        if (Furniture.Upright)
                        {
                            return "Tall box";
                        }
                        return "Long box";
                }
            }
            if (Building != null && string.IsNullOrEmpty(Building.Model) && string.IsNullOrEmpty(Building.Interaction))
            {
                switch (Building.Kind)
                {
                    case BuildingKind.Wall:
                        return "Wall";

                    case BuildingKind.Floor:
                        return "Floor";

                    case BuildingKind.FlimsyFloor:
                        return "Flimsy floor";

                    case BuildingKind.FlimsyWall:
                        return "Flimsy wall";
                }
            }
            return "";
        }

        internal bool Owns(PlacedPiece Target)
        {
            return Target != null && (Target == Furniture || Target == Building) && Name(Furniture, Building).Length > 0;
        }

        internal static bool ShapeTool(string Tool)
        {
            return Tool == "Add box" || Tool == "Clip wedge" || Tool == "Subtract";
        }

        internal BuildResult Preview(string Name, MapInfo.PieceSelection Destination, Vector3 Normal, bool Solid, float Tile, bool Grid, float Angle, int Floor)
        {
            BuildResult Result = new BuildResult();
            PlacedPiece Piece;
            if (Name == "Wall" || Name == "Floor" || Name == "Flimsy floor" || Name == "Flimsy wall")
            {
                BuildingItem Wall = BoxPlace.Wall(Tile, 0, 0);
                if (Name == "Floor" || Name == "Flimsy floor")
                {
                    Wall.Kind = BuildingKind.Floor;
                    Wall.Height = BuildFloor.Thickness;
                    if (Name == "Flimsy floor")
                    {
                        Wall.Kind = BuildingKind.FlimsyFloor;
                        Wall.Height = 1f;
                    }
                }
                else if (Name == "Flimsy wall")
                {
                    Wall.Kind = BuildingKind.FlimsyWall;
                    Wall.Length = 2f;
                    Wall.Height = Tile;
                }
                Result.BuildingGhost = Wall;
                Result.AddBuilding.Add(Wall);
                Piece = Wall;
            }
            else
            {
                BoxKind Kind = BoxKind.SmallCube;
                if (Name == "Step")
                {
                    Kind = BoxKind.Step;
                }
                else if (Name == "Long box" || Name == "Tall box")
                {
                    Kind = BoxKind.Long;
                }
                FurnitureItem Box = BoxPlace.Place(null, Vector3.Zero, Tile, Kind, null, Name == "Tall box");
                if (Kind == BoxKind.Step)
                {
                    Box.Height = Math.Min(Tile * .25f, PhysicsManager.CharacterStepHeight);
                }
                Result.FurnitureGhost = Box;
                Result.AddFurniture.Add(Box);
                Piece = Box;
            }
            if (Copying)
            {
                PlacedPiece Source = Furniture;
                if (Source == null)
                {
                    Source = Building;
                }
                Piece.Width = Source.Width;
                Piece.Length = Source.Length;
                Piece.Height = Source.Height;
                Piece.Swatch = Source.Swatch;
                Piece.Paint = Source.Paint;
                Piece.Price = Source.Price;
            }

            Vector3 Point = Destination.Point;
            if (Solid && Math.Abs(Normal.Y) < .05f)
            {
                Vector2 Face = new Vector2(Normal.X, Normal.Z);
                Vector2 Along = new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
                Vector2 Across = new Vector2(-Along.Y, Along.X);
                float Reach = .5f * (Math.Abs(Vector2.Dot(Face, Along)) * Piece.Width + Math.Abs(Vector2.Dot(Face, Across)) * Piece.Length);
                Point += new Vector3(Face * Reach, -Piece.Height * .5f);
            }
            else if (Solid && Normal.Y < 0f)
            {
                Point.Z -= Piece.Height;
            }
            if (Grid)
            {
                Point.X = MathF.Round(Point.X / 8f) * 8f;
                Point.Y = MathF.Round(Point.Y / 8f) * 8f;
            }
            Piece.SetTransform(Point, Angle);
            Piece.Floor = Floor;
            Vector3 Local = Destination.ToChunk(Point);
            Result.Valid = Destination.Structure != null || !ChunkCross.Outside(Destination.Chunk, Local.X, Local.Y);
            if (!Result.Valid)
            {
                Result.Reason = "Place the block center inside the destination chunk.";
            }
            return Result;
        }
    }

    internal sealed class BlockSizeEdit : WorldEdit
    {
        readonly MapInfo Chunk;
        readonly PlacedPiece Piece;
        Vector3 Size;
        // The base center, which moves when a single face is pushed.
        Vector3 Position;

        internal BlockSizeEdit(MapInfo Chunk, PlacedPiece Piece, Vector3 Size, Vector3 Position)
            : base("resize block")
        {
            this.Chunk = Chunk;
            this.Piece = Piece;
            this.Size = Size;
            this.Position = Position;
        }

        internal override bool Switch()
        {
            if (!PieceTransformEdit.Present(Chunk, Piece))
            {
                return false;
            }
            Vector3 Previous = new Vector3(Piece.Width, Piece.Length, Piece.Height);
            Piece.Width = Size.X;
            Piece.Length = Size.Y;
            Piece.Height = Size.Z;
            Size = Previous;
            Vector3 PreviousPosition = Piece.Position;
            Piece.SetTransform(Position, Piece.Angle);
            Position = PreviousPosition;
            Piece.Moved();
            if (Piece.Structure != null)
            {
                WorldStream.QueueWildStructureSave(Piece.Structure);
            }
            WorldStream.QueueChunkSave(Chunk);
            BuildingZones.Refresh(Chunk);
            return true;
        }
    }
}
