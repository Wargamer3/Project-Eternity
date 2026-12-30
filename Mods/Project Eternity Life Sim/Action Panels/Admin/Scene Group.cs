using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SceneGroup
    {
        internal enum Arrangements { Left, Right, Front, Back, WidthCenter, DepthCenter, Across, AlongDepth }

        internal readonly Dictionary<PlacedPiece, MapInfo> DicSelected;
        readonly List<PlacedPiece> ListPickOrder;
        internal bool Arranging;

        internal PlacedPiece Reference
        {
            get
            {
                if (ListPickOrder.Count == 0)
                {
                    return null;
                }
                return ListPickOrder[ListPickOrder.Count - 1];
            }
        }
        internal BuildResult Copies;
        internal bool Additive;
        internal float Radius;
        internal string PendingName;
        internal bool ReplaceName;
        // A pivot the player placed, shared by rotation, the move handles, the exact transform and mirroring. It is kept in world
        // coordinates and stays when the selection changes.
        internal bool HasPivotPoint;
        double PivotWorldX;
        double PivotWorldY;
        float PivotHeight;

        internal static string GroupFolder
        {
            get
            {
                return Path.Combine(AppContext.BaseDirectory, "Content", "Life Sim", "Catalog", "Groups");
            }
        }

        internal SceneGroup()
        {
            DicSelected = new Dictionary<PlacedPiece, MapInfo>();
            ListPickOrder = new List<PlacedPiece>();
        }

        internal void Select(PlacedPiece Piece, MapInfo Chunk, bool Extend)
        {
            if (!Extend)
            {
                Clear();
            }
            if (Piece == null)
            {
                return;
            }
            if (Extend && DicSelected.Remove(Piece))
            {
                ListPickOrder.Remove(Piece);
                return;
            }
            Include(Piece, Chunk);
        }

        internal void RemoveLocked(SceneVisibility Visibility)
        {
            for (int P = ListPickOrder.Count - 1; P >= 0; P--)
            {
                PlacedPiece Piece = ListPickOrder[P];
                if (Visibility.IsLocked(Piece))
                {
                    DicSelected.Remove(Piece);
                    ListPickOrder.RemoveAt(P);
                }
            }
            if (ListPickOrder.Count < 2)
            {
                Arranging = false;
            }
        }

        internal void Clear()
        {
            DicSelected.Clear();
            ListPickOrder.Clear();
            Arranging = false;
            PendingName = null;
        }

        // Adds the piece to the selection without toggling it off when it is already selected.
        public void Add(PlacedPiece Piece, MapInfo Chunk)
        {
            Include(Piece, Chunk);
        }

        public void Deselect(PlacedPiece Piece)
        {
            DicSelected.Remove(Piece);
            ListPickOrder.Remove(Piece);
            if (ListPickOrder.Count < 2)
            {
                Arranging = false;
            }
        }

        // The piece picked before the reference, or the reference when only one is selected.
        public PlacedPiece GetPreviousPick()
        {
            if (ListPickOrder.Count < 2)
            {
                return Reference;
            }
            return ListPickOrder[ListPickOrder.Count - 2];
        }

        void Include(PlacedPiece Piece, MapInfo Chunk)
        {
            if (!DicSelected.ContainsKey(Piece))
            {
                ListPickOrder.Add(Piece);
            }
            DicSelected[Piece] = Chunk;
        }

        public static bool SupportsProps(PlacedPiece Piece)
        {
            if (Piece is BuildingItem)
            {
                return Piece is BuildingItem { Kind: BuildingKind.Wall or BuildingKind.Window or BuildingKind.Floor or BuildingKind.OverheadBeam or BuildingKind.Beam };
            }
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            return Card != null && (Card.Page == CatalogPage.Surfaces || !string.IsNullOrEmpty(Card.RecessProp) || Piece.Interaction == NoticeboardNotes.BoardName
                || Card.Hanging != null && (Card.Hanging.Kind == HangingKinds.Chain || Card.Hanging.Kind == HangingKinds.Fitting));
        }

        internal bool CanSelectSupportedProps()
        {
            foreach (PlacedPiece Piece in ListPickOrder)
            {
                if (SupportsProps(Piece))
                {
                    return true;
                }
            }
            return false;
        }

        // Whether the prop rests on, hangs from or is fixed to the support: the surface when it is furniture, the building otherwise.
        // A sign counts only when both chains it hangs from are among the moving pieces.
        public static bool SupportsAttachment(FurnitureItem Surface, BuildingItem Building, FurnitureItem Prop, List<FurnitureItem> Furniture, List<BuildingItem> Buildings, float Tile,
            Dictionary<PlacedPiece, MapInfo> DicMoving)
        {
            CatalogItem Card = BuildCatalog.Find(Prop.Interaction);
            if (Card == null)
            {
                return false;
            }
            if (Surface != null)
            {
                switch (Card.Rule)
                {
                    case PlaceRule.Surface:
                        return Surface.Floor == Prop.Floor && Surface.FootprintContains(Prop.Position.X, Prop.Position.Y) && BuildPlan.SupportingFurniture(Prop, Furniture) == Surface;

                    case PlaceRule.Noticeboard:
                        return NoticeboardNotes.AttachedTo(Surface, Prop);

                    case PlaceRule.Hanging:
                        if (!HangingChains.AttachedTo(Surface, Prop))
                        {
                            return false;
                        }
                        if (Card.Hanging.Kind == HangingKinds.Sign)
                        {
                            HangingChains.SignSupports(Prop, Furniture, out FurnitureItem First, out FurnitureItem Second);
                            return First != null && Second != null && First != Second && DicMoving.ContainsKey(First) && DicMoving.ContainsKey(Second);
                        }
                        return true;
                }
                return false;
            }
            if (Building == null)
            {
                return false;
            }
            switch (Card.Rule)
            {
                case PlaceRule.Wall:
                    return BuildPlan.AttachedToWall(Prop, Card, Building);

                case PlaceRule.BeamCorner:
                    return WallPlan.IsBarBeam(Building) && BuildPlan.BeamCornerOn(Prop, Building);

                case PlaceRule.Hanging:
                    return (Building.Kind == BuildingKind.OverheadBeam || Building.Kind == BuildingKind.Floor) && HangingChains.CrownSupport(Prop, Tile, Buildings) == Building;

                case PlaceRule.Ceiling:
                    return BuildPlan.AttachedToCeiling(Prop, Building);
            }
            return false;
        }

        internal string IncludeSupportedProps(SceneVisibility Visibility)
        {
            PlacedPiece OriginalReference = Reference;
            List<string> ListNames = new List<string>();
            // Visit new supports as they enter the selection, including trays, chain links and noticeboards.
            for (int P = 0; P < ListPickOrder.Count; P++)
            {
                PlacedPiece Host = ListPickOrder[P];
                if (!SupportsProps(Host))
                {
                    continue;
                }
                MapInfo Chunk = DicSelected[Host];
                List<FurnitureItem> Furniture = Chunk.LooseFurniture;
                List<BuildingItem> Buildings = Chunk.LooseBuildings;
                if (Host.Structure != null)
                {
                    Furniture = Host.Structure.Furniture;
                    Buildings = Host.Structure.Buildings;
                }
                FurnitureItem Surface = Furniture.Find(Item => Item == Host);
                BuildingItem Building = Buildings.Find(Item => Item == Host);
                float Tile = MapCursor.TileOf(null);
                if (Chunk.MapMapContainer != null)
                {
                    Tile = MapCursor.TileOf(Chunk.MapMapContainer.ActiveMap);
                }
                foreach (FurnitureItem Prop in Furniture)
                {
                    if (DicSelected.ContainsKey(Prop) || Visibility.IsLocked(Prop) || !Visibility.Shows(Prop) || !SupportsAttachment(Surface, Building, Prop, Furniture, Buildings, Tile, DicSelected))
                    {
                        continue;
                    }
                    MapInfo PropChunk = Chunk;
                    if (Host.Structure != null)
                    {
                        MapInfo Loaded = ChunkCross.At(ChunkCross.Maps, Host.Structure.OriginX + Prop.Position.X, Host.Structure.OriginY + Prop.Position.Y);
                        if (Loaded != null)
                        {
                            PropChunk = Loaded;
                        }
                    }
                    Include(Prop, PropChunk);
                    ListNames.Add(Prop.Interaction);
                }
            }
            PickReference(OriginalReference);
            if (ListNames.Count == 0)
            {
                return "No additional supported props found.";
            }
            string Names = string.Join(", ", ListNames.GetRange(0, Math.Min(ListNames.Count, 3)));
            if (ListNames.Count > 3)
            {
                Names += " and " + (ListNames.Count - 3) + " more";
            }
            return "Added to selection: " + Names + ". Drag the selection or use Exact transform.";
        }

        internal void PickReference(PlacedPiece Piece)
        {
            if (Piece != null && Reference != Piece && ListPickOrder.Remove(Piece))
            {
                ListPickOrder.Add(Piece);
            }
        }

        internal void RemoveMissing()
        {
            List<PlacedPiece> ListMissing = null;
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicSelected)
            {
                if (!PieceTransformEdit.Present(Entry.Value, Entry.Key))
                {
                    if (ListMissing == null)
                    {
                        ListMissing = new List<PlacedPiece>();
                    }
                    ListMissing.Add(Entry.Key);
                }
            }
            if (ListMissing != null)
            {
                foreach (PlacedPiece Missing in ListMissing)
                {
                    DicSelected.Remove(Missing);
                    if (Missing.Structure == null)
                    {
                        foreach (MapInfo Chunk in WorldStream.ByCoord.Values)
                        {
                            if (PieceTransformEdit.Present(Chunk, Missing))
                            {
                                DicSelected.Add(Missing, Chunk);
                                break;
                            }
                        }
                    }
                    if (!DicSelected.ContainsKey(Missing))
                    {
                        ListPickOrder.Remove(Missing);
                    }
                }
            }
        }

        internal void BrushFurniture(ChunkSurfaceHit Hit, int Floor, IList<MapInfo> ListChunks, SceneVisibility Visibility = null)
        {
            PlacedPiece PreviousReference = Reference;
            if (Hit.Furniture != null && (Visibility == null || !Visibility.IsLocked(Hit.Furniture)))
            {
                Floor = Hit.Furniture.Floor;
                Include(Hit.Furniture, Hit.Chunk);
            }
            else if (Hit.Building != null)
            {
                Floor = Hit.Building.Floor;
            }
            foreach (MapInfo Chunk in ListChunks)
            {
                if (Chunk != null)
                {
                    AddWithin(Chunk.LooseFurniture, Chunk, Hit, Floor, Visibility);
                }
            }
            Vector3 Center = Hit.WorldPosition;
            List<Structure> ListHouses = new List<Structure>();
            WorldStream.Structures.Overlapping(Center.X - Radius, Center.Z - Radius, Center.X + Radius, Center.Z + Radius, ListHouses);
            foreach (Structure House in ListHouses)
            {
                if (House.PiecesLoaded)
                {
                    AddWithin(House.Furniture, Hit.Chunk, Hit, Floor, Visibility);
                }
            }
            if (Hit.Furniture != null)
            {
                PickReference(Hit.Furniture);
            }
            else
            {
                PickReference(PreviousReference);
            }
        }

        void AddWithin(IList<FurnitureItem> ListFurniture, MapInfo Chunk, ChunkSurfaceHit Hit, int Floor, SceneVisibility Visibility)
        {
            Vector3 Center = ChunkOrigin.Rebase(CursorGround.From(Hit.LocalPosition), Hit.Chunk, Chunk);
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                Vector3 Local = ChunkOrigin.PieceToChunk(Chunk, Furnishing, Furnishing.Position);
                Vector2 Offset = new Vector2(Local.X - Center.X, Local.Y - Center.Y);
                if ((Visibility == null || Visibility.Shows(Furnishing) && !Visibility.IsLocked(Furnishing)) && Furnishing.Floor == Floor && Offset.LengthSquared() <= Radius * Radius)
                {
                    Include(Furnishing, Chunk);
                }
            }
        }

        // Selects the pieces whose centers fall inside the box and that the filter includes. Without a chosen floor in the filter, the
        // box picks on the floor in view.
        internal void SelectBox(Rectangle Box, Viewport Pane, Matrix View, Matrix Projection, int Floor, IList<MapInfo> Chunks, SceneVisibility Visibility, bool Extend, SceneSelectionFilter Filter)
        {
            PlacedPiece PreviousReference = Reference;
            if (!Extend)
            {
                Clear();
            }
            if (Filter.Floor != SceneSelectionFilter.AnyFloor)
            {
                Floor = Filter.Floor;
            }
            PieceSight Sight = PlacedBoxDraw.SightOf(View, Projection, Floor, Visibility.CutFloors, Vector3.Zero, false);
            Matrix ViewProjection = View * Projection;
            List<MapInfo> ListChunks = new List<MapInfo>(Chunks);
            List<StructureWorld> ListWorlds = new List<StructureWorld>();

            void IncludeCenter(PlacedPiece Piece, BoxVolume Bounds, Vector3 Shift, MapInfo Home)
            {
                Vector3 Center = ChunkOrigin.ModelWorld(Bounds.Position, Shift);
                Center.Y += Bounds.Height * .5f;
                Vector4 Clip = Vector4.Transform(new Vector4(Center, 1f), ViewProjection);
                if (Clip.W <= 0f || Clip.Z < 0f || Clip.Z > Clip.W)
                {
                    return;
                }
                float X = Pane.X + (1f + Clip.X / Clip.W) * Pane.Width * .5f;
                float Y = Pane.Y + (1f - Clip.Y / Clip.W) * Pane.Height * .5f;
                if (X >= Box.Left && X < Box.Right && Y >= Box.Top && Y < Box.Bottom)
                {
                    if (Home == null)
                    {
                        Home = ChunkCross.At(ListChunks, Piece.Structure.OriginX + Piece.Position.X, Piece.Structure.OriginY + Piece.Position.Y);
                    }
                    if (Home != null)
                    {
                        Include(Piece, Home);
                    }
                }
            }

            void IncludePieces(IList<FurnitureItem> Furnishings, IList<BuildingItem> Buildings, Vector3 Shift, MapInfo Home)
            {
                foreach (FurnitureItem Furnishing in Furnishings)
                {
                    if (Furnishing.Floor != Floor || !Filter.IncludesFurnitureType(Furnishing) || Visibility.IsLocked(Furnishing) || !Visibility.Shows(Furnishing))
                    {
                        continue;
                    }
                    BoxVolume Bounds = Furnishing.VisibleBody();
                    if (Furnishing.Brushes != null && Furnishing.Brushes.Count > 0)
                    {
                        Bounds = Furnishing.Reach();
                    }
                    IncludeCenter(Furnishing, Bounds, Shift, Home);
                }
                {
                    foreach (BuildingItem Part in Buildings)
                    {
                        if (Part.Floor != Floor || !Filter.IncludesBuildingType(Part) || Visibility.IsLocked(Part) || !Visibility.Shows(Part) || (Part.Interaction == "Dirt Road" && RoadTile.IsStrip(Part)))
                        {
                            continue;
                        }
                        BoxVolume Bounds = Part.Body;
                        bool Opening = Part.Kind == BuildingKind.Window || Part.Kind == BuildingKind.Door;
                        if (Sight.HideAbove && (Opening || Part.Kind == BuildingKind.Wall) && PlacedBoxDraw.CutawayShell(Bounds, Opening, Shift, Sight.Eye, Sight.Forward, Sight.Look, out BoxVolume Stub))
                        {
                            if (Stub.Height < 1f)
                            {
                                continue;
                            }
                            Bounds = Stub;
                        }
                        IncludeCenter(Part, Bounds, Shift, Home);
                    }
                }
            }

            foreach (MapInfo Chunk in ListChunks)
            {
                if (Chunk == null)
                {
                    continue;
                }
                IncludePieces(Chunk.LooseFurniture, Chunk.LooseBuildings, ChunkOrigin.Near(Chunk), Chunk);
                if (Chunk.Structures != null && !ListWorlds.Contains(Chunk.Structures))
                {
                    ListWorlds.Add(Chunk.Structures);
                }
            }

            List<Structure> ListHouses = new List<Structure>();
            foreach (StructureWorld World in ListWorlds)
            {
                ListHouses.Clear();
                World.Overlapping(ListChunks, 0f, ListHouses);
                foreach (Structure House in ListHouses)
                {
                    if (House.PiecesLoaded)
                    {
                        IncludePieces(House.Furniture, House.Buildings, ChunkOrigin.Near(House.OriginX, House.OriginY), null);
                    }
                }
            }
            if (Extend)
            {
                PickReference(PreviousReference);
            }
        }

        internal List<Vector3> FramingCorners()
        {
            List<Vector3> ListCorners = new List<Vector3>(DicSelected.Count * BoundingBox.CornerCount);
            Vector3[] ArrayCorners = new Vector3[BoundingBox.CornerCount];
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicSelected)
            {
                GetPieceCorners(Entry.Key, Entry.Value, ArrayCorners);
                ListCorners.AddRange(ArrayCorners);
            }
            return ListCorners;
        }

        // The eight corners of the box the piece reaches, a door leaf by its visible body, in the pane's render coordinates and in the
        // order BoundingBox.GetCorners gives them.
        public static void GetPieceCorners(PlacedPiece Piece, MapInfo Chunk, Vector3[] ArrayCorners)
        {
            BoxVolume Bounds = Piece.Reach();
            if (Piece is FurnitureItem Furniture && Furniture.Kind == BoxKind.DoorLeaf)
            {
                Bounds = Furniture.VisibleBody();
            }
            Vector3 Shift = ChunkOrigin.Shift(Piece, ChunkOrigin.Near(Chunk));
            Vector3 Base = ChunkOrigin.ModelWorld(Bounds.Position, Shift);
            Vector3 Half = new Vector3(Bounds.Width, 0f, Bounds.Length) * .5f;
            BoundingBox Local = new BoundingBox(-Half, Half + Vector3.Up * Bounds.Height);
            Local.GetCorners(ArrayCorners);
            Matrix Rotation = Matrix.CreateRotationY(-Bounds.Angle);
            for (int C = 0; C < ArrayCorners.Length; C++)
            {
                ArrayCorners[C] = Base + Vector3.TransformNormal(ArrayCorners[C], Rotation);
            }
        }

        internal void SetPivotPoint(MapInfo Chunk, Vector3 Local)
        {
            HasPivotPoint = true;
            PivotWorldX = Chunk.MapMapContainer.OffsetX + Local.X;
            PivotWorldY = Chunk.MapMapContainer.OffsetY + Local.Y;
            PivotHeight = Local.Z;
        }

        internal void ClearPivotPoint()
        {
            HasPivotPoint = false;
        }

        // The placed pivot in the chunk's local frame.
        internal Vector3 GetPivotPoint(MapInfo Origin)
        {
            return ChunkOrigin.Rebase(new Vector3(0f, 0f, PivotHeight), PivotWorldX, PivotWorldY, Origin);
        }

        // The placed pivot when there is one, otherwise the reference piece, otherwise the center of the selection.
        internal Vector3 TransformPivot(MapInfo Origin, PlacedPiece ReferencePivot)
        {
            if (HasPivotPoint)
            {
                return GetPivotPoint(Origin);
            }
            if (ReferencePivot == null)
            {
                return Center(Origin);
            }
            MapInfo Home = DicSelected[ReferencePivot];
            return ChunkOrigin.Rebase(ChunkOrigin.PieceToChunk(Home, ReferencePivot, ReferencePivot.Position), Home, Origin);
        }

        internal Vector3 Center(MapInfo Origin)
        {
            Vector3 Sum = Vector3.Zero;
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicSelected)
            {
                Vector3 Local = ChunkOrigin.PieceToChunk(Entry.Value, Entry.Key, Entry.Key.Position);
                Local.Z += Entry.Key.Height * .5f;
                Sum += ChunkOrigin.Rebase(Local, Entry.Value, Origin);
            }
            return Sum / DicSelected.Count;
        }

        internal void BeginCopy()
        {
            Copies = null;
            if (DicSelected.Count == 0)
            {
                return;
            }
            MapInfo Origin = null;
            Vector3 Pivot = Vector3.Zero;
            float BaseHeight = float.MaxValue;
            int LowestFloor = int.MaxValue;
            BuildResult Group = new BuildResult();
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicSelected)
            {
                PlacedPiece Source = Entry.Key;
                if (!PieceTransformEdit.Present(Entry.Value, Source))
                {
                    return;
                }
                if (Origin == null)
                {
                    Origin = Entry.Value;
                }
                Vector3 Position = ChunkOrigin.PieceToChunk(Entry.Value, Source, Source.Position);
                Position = ChunkOrigin.Rebase(Position, Entry.Value, Origin);
                Pivot.X += Position.X;
                Pivot.Y += Position.Y;
                BaseHeight = Math.Min(BaseHeight, Position.Z);
                LowestFloor = Math.Min(LowestFloor, Source.Floor);
                PlacedPiece Copy = CopyPiece(Source, Group);
                Copy.SetTransform(Position, Source.Angle);
            }
            Pivot.X /= DicSelected.Count;
            Pivot.Y /= DicSelected.Count;
            Pivot.Z = BaseHeight;
            foreach (FurnitureItem Copy in Group.AddFurniture)
            {
                Copy.SetTransform(Copy.Position - Pivot, Copy.Angle);
                Copy.Floor -= LowestFloor;
            }
            foreach (BuildingItem Copy in Group.AddBuilding)
            {
                Copy.SetTransform(Copy.Position - Pivot, Copy.Angle);
                Copy.Floor -= LowestFloor;
            }
            Group.Valid = true;
            Copies = Group;
        }

        internal bool SaveGroup(out string Message)
        {
            string Name = PendingName.Trim();
            if (!IsValidGroupName(Name))
            {
                Message = "Enter a valid group name (1 to 80 characters).";
                return false;
            }
            BeginCopy();
            if (Copies == null)
            {
                Message = "The selected pieces are no longer available.";
                return false;
            }
            // Each member gets its own key, so the links of its placements do not depend on the names of its pieces.
            foreach (BuildingItem Member in Copies.AddBuilding)
            {
                Member.CatalogMemberId = Guid.NewGuid();
            }
            foreach (FurnitureItem Member in Copies.AddFurniture)
            {
                Member.CatalogMemberId = Guid.NewGuid();
            }
            string Temporary = Path.Combine(GroupFolder, Path.GetRandomFileName());
            string Destination = Path.Combine(GroupFolder, Name + ".bin");
            try
            {
                Directory.CreateDirectory(GroupFolder);
                if (File.Exists(Destination))
                {
                    Message = "That group name is already in the Catalog.";
                    return false;
                }
                StructureFile.WriteGroup(Temporary, Copies);
                File.Move(Temporary, Destination);
                PendingName = null;
                Message = "Saved " + Name + " to the Assets tab.";
                return true;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is NotSupportedException)
            {
                Message = "Could not save group: " + Error.Message;
                return false;
            }
            finally
            {
                Copies = null;
                if (File.Exists(Temporary))
                {
                    File.Delete(Temporary);
                }
            }
        }

        // A name the Groups folder can hold as one file: 1 to 80 characters, no folder and no trailing dot.
        public static bool IsValidGroupName(string Name)
        {
            return Name.Length > 0 && Name.Length <= 80 && Name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !Name.EndsWith(".") && Name == Path.GetFileName(Name);
        }

        internal static PlacedPiece CopyPiece(PlacedPiece Source, BuildResult Group)
        {
            PlacedPiece Copy;
            if (Source is FurnitureItem Original)
            {
                FurnitureItem Furnishing = new FurnitureItem();
                Furnishing.Kind = Original.Kind;
                Furnishing.Upright = Original.Upright;
                Furnishing.Open = Original.Open;
                Furnishing.Locked = Original.Locked;
                Furnishing.DoorSwing = Original.DoorSwing;
                Furnishing.DeskOpening = Original.DeskOpening;
                Furnishing.CopyEmitter(Original);
                if (Original.Interaction == "Dungeon Gate")
                {
                    Furnishing.EntranceId = Guid.NewGuid();
                }
                if (Original.Brushes != null)
                {
                    Furnishing.Brushes = new List<ConvexBrush>();
                    foreach (ConvexBrush Brush in Original.Brushes)
                    {
                        Furnishing.Brushes.Add(Brush.Clone());
                    }
                }
                Group.AddFurniture.Add(Furnishing);
                Copy = Furnishing;
            }
            else
            {
                BuildingItem Building = new BuildingItem();
                Building.Kind = ((BuildingItem)Source).Kind;
                Group.AddBuilding.Add(Building);
                Copy = Building;
            }
            Copy.Body = Source.Body;
            Copy.Interaction = Source.Interaction;
            Copy.Price = Source.Price;
            Copy.Swatch = Source.Swatch;
            Copy.Paint = Source.Paint;
            Copy.Model = Source.Model;
            Copy.ModelMeters = Source.ModelMeters;
            Copy.ModelShift = Source.ModelShift;
            return Copy;
        }

        static Vector3 Destination(PlacedPiece Copy, Vector3 Center, float Angle)
        {
            return Center + Vector3.Transform(Copy.Position, Matrix.CreateRotationZ(Angle));
        }

        bool InOneContainer(MapInfo.PieceSelection Home, float Angle)
        {
            if (Home.Structure != null || Home.Lot != null)
            {
                return true;
            }
            foreach (FurnitureItem Copy in Copies.AddFurniture)
            {
                Vector3 Point = Destination(Copy, Home.Point, Angle);
                if (ChunkCross.Outside(Home.Chunk, Point.X, Point.Y))
                {
                    return false;
                }
            }
            foreach (BuildingItem Copy in Copies.AddBuilding)
            {
                Vector3 Point = Destination(Copy, Home.Point, Angle);
                if (ChunkCross.Outside(Home.Chunk, Point.X, Point.Y))
                {
                    return false;
                }
            }
            return true;
        }

        internal WorldEdit Place(MapInfo.PieceSelection Home, float Angle, int Floor, PlaySession Session)
        {
            Vector3 Center = Home.Point;
            bool AcrossChunks = !InOneContainer(Home, Angle);
            if (AcrossChunks)
            {
                Center = Vector3.UnitZ * Home.Point.Z;
            }
            foreach (FurnitureItem Copy in Copies.AddFurniture)
            {
                PlacePiece(Copy, Center, Angle, Floor);
            }
            foreach (BuildingItem Copy in Copies.AddBuilding)
            {
                PlacePiece(Copy, Center, Angle, Floor);
            }
            string Label = "duplicate " + (Copies.AddFurniture.Count + Copies.AddBuilding.Count) + " scene pieces";
            WorldEdit Edit;
            if (AcrossChunks)
            {
                Vector3 Origin = new Vector3(Home.Point.X, Home.Point.Y, 0f);
                Edit = new HousePlacementEdit(Label, Home.Chunk, Origin, 0f, Copies.AddBuilding, Copies.AddFurniture);
            }
            else
            {
                Edit = new ArchitecturePlacementEdit(Label, Home, Copies, Session, false);
            }
            Copies = null;
            return Edit;
        }

        void PlacePiece(PlacedPiece Copy, Vector3 Center, float Angle, int Floor)
        {
            Copy.SetTransform(Destination(Copy, Center, Angle), Copy.Angle + Angle);
            Copy.Floor += Floor;
        }
    }
}