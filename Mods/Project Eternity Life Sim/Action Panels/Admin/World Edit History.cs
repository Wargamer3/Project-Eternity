using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal abstract class WorldEdit
    {
        internal readonly string Label;

        protected WorldEdit(string Label)
        {
            this.Label = Label;
        }

        internal abstract bool Switch();
    }

    internal sealed class WorldEditHistory
    {
        readonly List<WorldEdit> ListEdits;
        // How many of the kept edits are applied; the edits after it were undone and can be redone.
        internal int Position { get; private set; }
        internal int Revision { get; private set; }

        internal WorldEditHistory()
        {
            ListEdits = new List<WorldEdit>();
        }

        internal void Add(WorldEdit Edit)
        {
            ListEdits.RemoveRange(Position, ListEdits.Count - Position);
            ListEdits.Add(Edit);
            Revision++;
            if (ListEdits.Count > 40)
            {
                ListEdits.RemoveAt(0);
            }
            Position = ListEdits.Count;
        }

        internal int GetCount()
        {
            return ListEdits.Count;
        }

        internal string GetLabel(int Index)
        {
            return ListEdits[Index].Label;
        }

        internal string Step(bool Forward)
        {
            if (TerrainDigging.Busy)
            {
                return TerrainDigging.Status;
            }
            int Index = Position - 1;
            if (Forward)
            {
                Index = Position;
            }
            if (Index < 0 || Index >= ListEdits.Count)
            {
                return "History is empty in this direction.";
            }
            WorldEdit Edit = ListEdits[Index];
            if (!Edit.Switch())
            {
                return "The edited objects have changed or unloaded.";
            }
            if (TerrainDigging.Busy)
            {
                return TerrainDigging.Status;
            }
            FinishStep(Forward);
            if (Forward)
            {
                return "Redid " + Edit.Label;
            }
            return "Undid " + Edit.Label;
        }

        internal void FinishStep(bool Forward)
        {
            Revision++;
            if (Forward)
            {
                Position++;
            }
            else
            {
                Position--;
            }
        }
    }

    internal sealed class CharacterAssignmentEdit : WorldEdit
    {
        readonly List<PlayerCharacter> Assigned;
        readonly PlayerCharacter Member;
        int From;
        int To;

        internal CharacterAssignmentEdit(List<PlayerCharacter> Assigned, PlayerCharacter Member, int Destination)
            : base(Member.Name + " slot assignment")
        {
            this.Assigned = Assigned;
            this.Member = Member;
            From = Assigned.IndexOf(Member);
            To = Destination;
        }

        internal override bool Switch()
        {
            int Last = Assigned.Count;
            if (From >= 0)
            {
                Last--;
            }
            if (From == To || Assigned.IndexOf(Member) != From || To < -1 || To > Last)
            {
                return false;
            }
            if (From >= 0)
            {
                Assigned.RemoveAt(From);
            }
            if (To >= 0)
            {
                Assigned.Insert(To, Member);
            }
            int Previous = From;
            From = To;
            To = Previous;
            return true;
        }
    }

    internal sealed class PieceTransformEdit : WorldEdit
    {
        readonly MapInfo Chunk;
        readonly PlacedPiece Piece;
        Vector3 Position;
        float Angle;

        internal PieceTransformEdit(MapInfo Chunk, PlacedPiece Piece, Vector3 Position, float Angle)
            : base("transform")
        {
            this.Chunk = Chunk;
            this.Piece = Piece;
            this.Position = Position;
            this.Angle = Angle;
        }

        internal static bool Present(MapInfo Chunk, PlacedPiece Piece)
        {
            if (Piece == null || Chunk == null || !WorldStream.ByCoord.TryGetValue(WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ), out MapInfo Loaded) || Loaded != Chunk)
            {
                return false;
            }
            if (Piece.Structure != null)
            {
                return Piece.Structure.World == WorldStream.Structures && Piece.Structure.Alive && Piece.Structure.PiecesLoaded;
            }
            foreach (BuildingItem Building in Chunk.LooseBuildings)
            {
                if (Building == Piece)
                {
                    return true;
                }
            }
            foreach (FurnitureItem Furniture in Chunk.LooseFurniture)
            {
                if (Furniture == Piece)
                {
                    return true;
                }
            }
            return false;
        }

        internal override bool Switch()
        {
            if (!Present(Chunk, Piece))
            {
                return false;
            }
            Vector3 PreviousPosition = Piece.Position;
            float PreviousAngle = Piece.Angle;
            Piece.SetTransform(Position, Angle);
            Position = PreviousPosition;
            Angle = PreviousAngle;
            if (Piece.Structure != null)
            {
                WorldStream.QueueWildStructureSave(Piece.Structure);
            }
            WorldStream.QueueChunkSave(Chunk);
            BuildingZones.Refresh(Chunk);
            return true;
        }
    }

    internal sealed class BuildingNameEdit : WorldEdit
    {
        readonly StructureWorld World;
        readonly int Id;
        string Name;

        internal BuildingNameEdit(Structure House, string Name)
            : base("building name")
        {
            World = House.World;
            Id = House.Id;
            this.Name = string.Empty;
            if (Name != null)
            {
                this.Name = Name.Trim();
            }
        }

        internal override bool Switch()
        {
            if (World != WorldStream.Structures)
            {
                return false;
            }
            Structure House = World.Find(Id);
            if (House == null || !House.Alive || House.Name == Name)
            {
                return false;
            }
            WorldStream.QueueWildStructureSave(House);
            string PreviousName = House.Name;
            House.Name = Name;
            Name = PreviousName;
            return true;
        }
    }

    internal sealed class HousePlacementEdit : WorldEdit
    {
        readonly MapInfo Chunk;
        readonly int Id;
        readonly double OriginX;
        readonly double OriginY;
        readonly List<BuildingItem> ListBuildings;
        readonly List<FurnitureItem> ListFurniture;
        Structure House;
        string BuildingName = string.Empty;

        internal HousePlacementEdit(string Name, MapInfo Chunk, Vector3 Ground, float Angle, List<BuildingItem> ListBuildings, List<FurnitureItem> ListFurniture)
            : base(Name)
        {
            this.Chunk = Chunk;
            this.ListBuildings = ListBuildings;
            this.ListFurniture = ListFurniture;
            OriginX = Convert.ToDouble(Chunk.MapMapContainer.OffsetX) + Ground.X;
            OriginY = Convert.ToDouble(Chunk.MapMapContainer.OffsetY) + Ground.Y;
            Id = WorldStream.Structures.NextId;
            foreach (BuildingItem Building in ListBuildings)
            {
                Orient(Building, Angle, Ground.Z);
            }
            foreach (FurnitureItem Furniture in ListFurniture)
            {
                Orient(Furniture, Angle, Ground.Z);
            }
        }

        internal static void Orient(PlacedPiece Piece, float Angle, float Ground)
        {
            Vector3 Point = Piece.Position;
            float C = MathF.Cos(Angle);
            float S = MathF.Sin(Angle);
            Piece.Position = new Vector3(Point.X * C - Point.Y * S, Point.X * S + Point.Y * C, Point.Z + Ground);
            Piece.Angle += Angle;
        }

        internal override bool Switch()
        {
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ), out MapInfo Loaded) || Loaded != Chunk)
            {
                return false;
            }
            if (House == null)
            {
                House = WorldStream.Structures.RestoreWild(Id, Chunk, OriginX, OriginY, ListBuildings, ListFurniture, BuildingName);
            }
            else
            {
                if (!House.Alive || House.Count != ListBuildings.Count + ListFurniture.Count)
                {
                    return false;
                }
                foreach (BuildingItem Building in ListBuildings)
                {
                    if (Building.Structure != House)
                    {
                        return false;
                    }
                }
                foreach (FurnitureItem Furniture in ListFurniture)
                {
                    if (Furniture.Structure != House)
                    {
                        return false;
                    }
                }
                foreach (FurnitureItem Furniture in ListFurniture)
                {
                    House.World.Remove(Furniture);
                }
                foreach (BuildingItem Building in ListBuildings)
                {
                    House.World.Remove(Building);
                }
                BuildingName = House.Name;
                House = null;
            }
            WorldStream.QueueChunkSave(Chunk);
            BuildingZones.Refresh(Chunk);
            return true;
        }
    }

    // A house dropped from the catalog outside a lot, with the ground under it levelled to its base in the same undo step.
    internal sealed class GradedHousePlacementEdit : WorldEdit
    {
        readonly HousePlacementEdit Placement;
        // World space, turned with the house.
        readonly LotRect Footprint;
        readonly float GroundLevel;
        readonly WorldTerrainStroke Grading;
        bool Graded;

        internal GradedHousePlacementEdit(string Name, MapInfo Chunk, Vector3 Ground, float Angle, List<BuildingItem> ListBuildings, List<FurnitureItem> ListFurniture)
            : base(Name)
        {
            // Measured before HousePlacementEdit turns the pieces, while they are still in the house's own frame.
            Footprint = GetFootprint(Chunk, Ground, Angle, GetFootprintParts(ListBuildings, ListFurniture));
            GroundLevel = Ground.Z;
            Grading = new WorldTerrainStroke(TerrainStroke.Flatten);
            Placement = new HousePlacementEdit(Name, Chunk, Ground, Angle, ListBuildings, ListFurniture);
        }

        // The walls and floors of a house show where it stands. An entrance that is a building of its own has none.
        static List<PlacedPiece> GetFootprintParts(List<BuildingItem> ListBuildings, List<FurnitureItem> ListFurniture)
        {
            List<PlacedPiece> ListPart = new List<PlacedPiece>(ListBuildings);
            if (ListPart.Count == 0)
            {
                ListPart.AddRange(ListFurniture);
            }

            return ListPart;
        }

        static LotRect GetFootprint(MapInfo Chunk, Vector3 Ground, float Angle, List<PlacedPiece> ListPart)
        {
            Vector2 Min = new Vector2(float.MaxValue);
            Vector2 Max = new Vector2(float.MinValue);
            foreach (PlacedPiece Part in ListPart)
            {
                Vector2 Center = new Vector2(Part.Body.Position.X, Part.Body.Position.Y);
                Vector2 Along = new Vector2(MathF.Cos(Part.Body.Angle), MathF.Sin(Part.Body.Angle)) * (Part.Body.Width * .5f);
                Vector2 Across = new Vector2(-MathF.Sin(Part.Body.Angle), MathF.Cos(Part.Body.Angle)) * (Part.Body.Length * .5f);
                Vector2[] ArrayCorner = { Center + Along + Across, Center + Along - Across, Center - Along + Across, Center - Along - Across };
                foreach (Vector2 Corner in ArrayCorner)
                {
                    Min = Vector2.Min(Min, Corner);
                    Max = Vector2.Max(Max, Corner);
                }
            }

            Vector2 LocalCenter = (Min + Max) * .5f;
            float C = MathF.Cos(Angle);
            float S = MathF.Sin(Angle);
            Vector2 Origin = new Vector2(Chunk.MapMapContainer.OffsetX + Ground.X, Chunk.MapMapContainer.OffsetY + Ground.Y);
            Vector2 WorldCenter = Origin + new Vector2(LocalCenter.X * C - LocalCenter.Y * S, LocalCenter.X * S + LocalCenter.Y * C);
            return new LotRect(WorldCenter, (Max - Min) * .5f, Angle);
        }

        internal override bool Switch()
        {
            if (!Placement.Switch())
            {
                return false;
            }

            if (!Graded)
            {
                BuildingZones.GradeFootprint(Footprint, GroundLevel, Grading);
                Graded = true;
                return true;
            }

            // The ground can no longer follow, so the house goes back as well.
            if (!Grading.Switch())
            {
                Placement.Switch();
                return false;
            }

            return true;
        }
    }

    internal sealed class FurniturePlacementEdit : WorldEdit
    {
        readonly MapInfo.PieceSelection Selection;
        readonly FurnitureItem Piece;
        bool Placed;

        internal FurniturePlacementEdit(MapInfo.PieceSelection Selection, FurnitureItem Piece)
            : base(Piece.Interaction)
        {
            this.Selection = Selection;
            this.Piece = Piece;
        }

        internal override bool Switch()
        {
            MapInfo Chunk = Selection.Chunk;
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ), out MapInfo Loaded) || Loaded != Chunk)
            {
                return false;
            }
            MapInfo.PieceSelection Destination = Selection;
            if (Selection.Structure != null)
            {
                Structure Current = null;
                foreach (Structure Building in WorldStream.Structures.Structures)
                {
                    if (Building.Id == Selection.Structure.Id)
                    {
                        Current = Building;
                        break;
                    }
                }
                if (Current == null && Selection.Lot != null && Selection.Lot.Structure == null)
                {
                    Destination = Chunk.SelectPieces(Selection.ToChunk(Selection.Point));
                }
                else if (Current == null || !Current.PiecesLoaded)
                {
                    return false;
                }
                else
                {
                    Destination = new MapInfo.PieceSelection(Chunk, Current.Lot, Current, Current.Furniture, Current.Buildings, Selection.Point);
                }
            }
            if (Placed)
            {
                if (!Destination.Furniture.Contains(Piece) || HangingChains.UnsupportedAfterRemoving(Piece, Destination.Furniture) != null || NoticeboardNotes.Attached(Piece, Destination.Furniture) != null)
                {
                    return false;
                }
                Vector3 Local = Piece.Position;
                BoxPlace.Drop(Chunk, Piece);
                Piece.Position = Local;
            }
            else
            {
                BoxPlace.Keep(Destination, Piece);
            }
            Placed = !Placed;
            return true;
        }
    }
}
