using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks every building of the map and the loose props of the loaded chunks a few at a time each frame: blocked doors and
    // stairs, seats no one reaches, cut-off rooms, stairs and ladders that join nothing, gaps in the walls and roofs, missing floors,
    // buildings that touch each other, props with nothing under them, missing model, effect and sound files, catalog names the build catalog
    // does not know, and world logic nodes that name a missing area, lack a door or a point, or are not linked. After an edit or an undo, only the buildings whose content changed are checked again.
    // Buildings with issues stay loaded while the panel is open so their pieces can be selected.
    sealed class MapValidation
    {
        const long FrameBudget = 8;
        // Buildings surveyed ahead of the one being looked at from inside.
        const int MostWaitingInspections = 4;
        // Two buildings built side by side may share a face.
        const float TouchTolerance = 2f;

        public readonly List<MapIssue> ListIssues;
        readonly Queue<Structure> QueueHouses;
        readonly Queue<MapInfo> QueueChunks;
        readonly List<Structure> ListHeldHouses;
        readonly Dictionary<Structure, long> DicSignatureByHouse;
        readonly Dictionary<string, bool> DicFoundByModel;
        // Whether each effect animation and sound file exists, by the path the piece names.
        readonly Dictionary<string, bool> DicFoundByDependency;
        readonly HashSet<int> SetReportedRooms;
        // The buildings to look at from inside, one at a time beside the game. The first one is being looked at when IsInspecting.
        readonly Queue<HouseInspection> QueueInspections;
        bool IsInspecting;
        ModelSurfaceShelf Shelf;
        // The playtests whose structures changed since they last ran, gathered by the editor each frame while the panel is open.
        public readonly List<SavedNpcPlaytest> ListStaleTests;
        // Which issues the list and the view show.
        public readonly MapIssueFilter Filter;
        bool Opened;
        int Revision;
        int ScannedHouses;
        int TotalHouses;
        int ScannedChunks;
        public bool ShowsTests;
        // The issue picked in the list, or null.
        public MapIssue SelectedIssue;
        public int FirstRow;
        public int FirstTestRow;

        public MapValidation()
        {
            ListIssues = new List<MapIssue>();
            QueueHouses = new Queue<Structure>();
            QueueChunks = new Queue<MapInfo>();
            ListHeldHouses = new List<Structure>();
            DicSignatureByHouse = new Dictionary<Structure, long>();
            DicFoundByModel = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            DicFoundByDependency = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            SetReportedRooms = new HashSet<int>();
            QueueInspections = new Queue<HouseInspection>();
            Shelf = new ModelSurfaceShelf();
            ListStaleTests = new List<SavedNpcPlaytest>();
            Filter = new MapIssueFilter();
        }

        public bool IsOpen()
        {
            return Opened;
        }

        public bool IsScanning()
        {
            return QueueHouses.Count > 0 || QueueChunks.Count > 0 || QueueInspections.Count > 0;
        }

        public void Open(int Revision)
        {
            Opened = true;
            ShowsTests = false;
            FirstRow = 0;
            FirstTestRow = 0;
            Rescan(Revision);
        }

        public void Close()
        {
            Clear();
            Opened = false;
        }

        // Forgets every result and checks the whole map again.
        public void Rescan(int Revision)
        {
            Clear();
            this.Revision = Revision;
            DicFoundByModel.Clear();
            foreach (Structure House in WorldStream.Structures.Structures)
            {
                if (House.Alive)
                {
                    QueueHouses.Enqueue(House);
                }
            }
            TotalHouses = QueueHouses.Count;
            QueueLoadedChunks();
            LogicGraph.AddIssues(WorldStream.Slot.Logic, ListIssues);
        }

        void Clear()
        {
            foreach (Structure House in ListHeldHouses)
            {
                House.EditorViewCount--;
            }
            ListHeldHouses.Clear();
            ListIssues.Clear();
            QueueHouses.Clear();
            QueueChunks.Clear();
            QueueInspections.Clear();
            IsInspecting = false;
            // The last inspection may still read the old one.
            Shelf = new ModelSurfaceShelf();
            DicSignatureByHouse.Clear();
            // A rescan sees model, effect and sound files added since, such as by a package import.
            DicFoundByModel.Clear();
            DicFoundByDependency.Clear();
            ScannedHouses = 0;
            TotalHouses = 0;
            ScannedChunks = 0;
            SelectedIssue = null;
        }

        void QueueLoadedChunks()
        {
            foreach (MapInfo Map in WorldStream.ByCoord.Values)
            {
                if (Map.BodyReady)
                {
                    QueueChunks.Enqueue(Map);
                }
            }
        }

        // Checks again what an edit or an undo changed, then spends the frame's share on the queue, and lists the issues the filter shows.
        public void Refresh(int Revision, int ShownFloor)
        {
            if (!Opened)
            {
                return;
            }
            Filter.Refresh(ListIssues, ShownFloor);
            if (Revision != this.Revision)
            {
                this.Revision = Revision;
                QueueChangedHouses();
            }
            Stopwatch Clock = Stopwatch.StartNew();
            while (QueueHouses.Count > 0 && QueueInspections.Count < MostWaitingInspections && Clock.ElapsedMilliseconds < FrameBudget)
            {
                ScanHouse(QueueHouses.Dequeue());
            }
            while (QueueHouses.Count == 0 && QueueChunks.Count > 0 && Clock.ElapsedMilliseconds < FrameBudget)
            {
                ScanChunk(QueueChunks.Dequeue());
            }
            AdvanceInspections();
        }

        void AdvanceInspections()
        {
            if (IsInspecting && QueueInspections.Peek().IsFinished())
            {
                HouseInspection Finished = QueueInspections.Dequeue();
                IsInspecting = false;
                Finished.Finish();
                AddInspectionIssues(Finished);
            }
            if (!IsInspecting && QueueInspections.Count > 0)
            {
                QueueInspections.Peek().Start();
                IsInspecting = true;
            }
        }

        // A building changed since then is already waiting to be checked again.
        void AddInspectionIssues(HouseInspection Finished)
        {
            long Signature;
            if (!DicSignatureByHouse.TryGetValue(Finished.House, out Signature) || Signature != Finished.Signature)
            {
                return;
            }
            BuildingInspection Inspection = Finished.Inspection;
            if (!Inspection.HasHole() && !Inspection.LacksFloor())
            {
                return;
            }
            StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, Finished.House);
            HoldHouse(Finished.House);
            if (Inspection.HasHole())
            {
                AddPlaceIssue(MapIssue.Kinds.HoleInWalls, Finished.House, Inspection.GetHoleStorey(), "daylight comes through a gap", null, Inspection.HolePlace);
            }
            if (Inspection.LacksFloor())
            {
                AddPlaceIssue(MapIssue.Kinds.MissingFloor, Finished.House, 0, "the ground shows through the floor", null, Inspection.BarePlace);
            }
        }

        void QueueChangedHouses()
        {
            List<Structure> ListScanned = new List<Structure>(DicSignatureByHouse.Keys);
            foreach (Structure House in ListScanned)
            {
                if (!House.Alive)
                {
                    RemoveIssuesOf(House);
                    DicSignatureByHouse.Remove(House);
                }
                else if (House.PiecesLoaded && StructureSignature.Of(House) != DicSignatureByHouse[House] && !QueueHouses.Contains(House))
                {
                    RemoveIssuesOf(House);
                    QueueHouses.Enqueue(House);
                    TotalHouses++;
                }
            }
            foreach (Structure House in WorldStream.Structures.Structures)
            {
                if (House.Alive && !DicSignatureByHouse.ContainsKey(House) && !QueueHouses.Contains(House))
                {
                    QueueHouses.Enqueue(House);
                    TotalHouses++;
                }
            }
            for (int I = ListIssues.Count - 1; I >= 0; I--)
            {
                if (ListIssues[I].House == null)
                {
                    ListIssues.RemoveAt(I);
                }
            }
            QueueChunks.Clear();
            ScannedChunks = 0;
            QueueLoadedChunks();
            LogicGraph.AddIssues(WorldStream.Slot.Logic, ListIssues);
            if (!ListIssues.Contains(SelectedIssue))
            {
                SelectedIssue = null;
            }
        }

        void RemoveIssuesOf(Structure House)
        {
            for (int I = ListIssues.Count - 1; I >= 0; I--)
            {
                if (ListIssues[I].House == House || ListIssues[I].Neighbor == House)
                {
                    ListIssues.RemoveAt(I);
                }
            }
            if (ListHeldHouses.Remove(House))
            {
                House.EditorViewCount--;
            }
        }

        void ScanHouse(Structure House)
        {
            ScannedHouses++;
            if (!House.Alive)
            {
                return;
            }
            StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, House);
            int Before = ListIssues.Count;
            DicSignatureByHouse[House] = StructureSignature.Of(House);
            if (House.Lot != null)
            {
                SurveyHouse(House);
                CheckNeighbors(House);
            }
            CheckProps(House, null, House.Furniture, House.Buildings);
            foreach (BuildingItem Part in House.Buildings)
            {
                CheckModel(House, null, Part, null);
                CheckEffect(House, null, Part, null, ChimneySmoke.GetSmokeAnimation(Part.Model));
            }
            if (ListIssues.Count > Before)
            {
                HoldHouse(House);
            }
        }

        void HoldHouse(Structure House)
        {
            if (!ListHeldHouses.Contains(House))
            {
                ListHeldHouses.Add(House);
                House.EditorViewCount++;
            }
        }

        void ScanChunk(MapInfo Map)
        {
            ScannedChunks++;
            if (Map.LooseFurniture != null)
            {
                CheckProps(null, Map, Map.LooseFurniture, null);
            }
        }

        // The ways, seats and rooms of a lot building, from an interior survey walked from the lot entrance.
        void SurveyHouse(Structure House)
        {
            InteriorSurvey Survey = new InteriorSurvey(House, House.Lot);
            BuildingInspection Inspection = new BuildingInspection(House, Survey, Shelf);
            if (Inspection.HasRooms())
            {
                QueueInspections.Enqueue(new HouseInspection(House, DicSignatureByHouse[House], Inspection));
            }
            foreach (InteriorLink ActiveLink in Survey.ListLinks)
            {
                if (!ActiveLink.IsBlocked())
                {
                    continue;
                }
                int Storey = Survey.ListRooms[ActiveLink.FirstRoom].Storey;
                string Blocker = InteriorSurvey.GetPieceName(ActiveLink.Blocker);
                if (ActiveLink.Kind == InteriorLink.Kinds.Door)
                {
                    AddHouseIssue(MapIssue.Kinds.BlockedDoor, House, Storey, "door blocked by " + Blocker, ActiveLink.Blocker);
                }
                else
                {
                    AddHouseIssue(MapIssue.Kinds.BlockedStairs, House, Storey, "stairs blocked by " + Blocker, ActiveLink.Blocker);
                }
            }
            foreach (PlacedPiece Climb in Survey.ListUnlinkedClimbs)
            {
                AddHouseIssue(MapIssue.Kinds.MissingClimbLink, House, Survey.GetStorey(Climb.Position.Z), InteriorSurvey.GetPieceName(Climb) + " leads into no room", Climb);
            }
            if (Survey.StartRoom < 0)
            {
                AddHouseIssue(MapIssue.Kinds.NoEntrance, House, 0, "no way in from outside", null);
                return;
            }

            SetReportedRooms.Clear();
            foreach (FurnitureItem Seat in House.Furniture)
            {
                if (Seat.Kind == BoxKind.DoorLeaf || !FurnitureUse.IsSeat(Seat))
                {
                    continue;
                }
                int Storey = Survey.GetStorey(Seat.Position.Z);
                int Room = Survey.GetRoomNear(Storey, new Vector2(Seat.Position.X, Seat.Position.Y), 2);
                if (Room < 0 || Survey.ListRooms[Room].Access == InteriorRoom.Accesses.Reachable)
                {
                    continue;
                }
                InteriorRoom SeatRoom = Survey.ListRooms[Room];
                string Why = SeatRoom.Name + " has no way in";
                if (SeatRoom.Access == InteriorRoom.Accesses.Blocked)
                {
                    Why = SeatRoom.Name + " is blocked by " + InteriorSurvey.GetPieceName(SeatRoom.Blocker);
                }
                AddHouseIssue(MapIssue.Kinds.UnreachableSeat, House, Storey, InteriorSurvey.GetPieceName(Seat) + " can't be reached: " + Why, Seat);
                SetReportedRooms.Add(Room);
            }
            foreach (FurnitureItem Furnishing in House.Furniture)
            {
                // No one needs to go to what hangs out of the way.
                if (Furnishing.Kind == BoxKind.DoorLeaf || Furnishing.Kind == BoxKind.Passable || string.IsNullOrEmpty(Furnishing.Interaction))
                {
                    continue;
                }
                int Storey = Survey.GetStorey(Furnishing.Position.Z);
                int Room = Survey.GetRoomNear(Storey, new Vector2(Furnishing.Position.X, Furnishing.Position.Y), 2);
                if (Room < 0 || Survey.ListRooms[Room].Access != InteriorRoom.Accesses.Disconnected || !SetReportedRooms.Add(Room))
                {
                    continue;
                }
                AddHouseIssue(MapIssue.Kinds.CutOffRoom, House, Storey, Survey.ListRooms[Room].Name + " has no way in", Furnishing);
            }
        }

        // The other buildings whose walls or roof run into this one. Each pair is listed once.
        void CheckNeighbors(Structure House)
        {
            foreach (Structure Neighbor in WorldStream.Structures.Structures)
            {
                if (Neighbor == House || Neighbor.Lot == null || !Neighbor.Alive || !House.Bounds.Intersects(Neighbor.Bounds) || HasTouchingIssue(House, Neighbor))
                {
                    continue;
                }
                StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, Neighbor);
                BuildingItem Part = GetTouchingPart(House, Neighbor);
                if (Part != null)
                {
                    AddHouseIssue(MapIssue.Kinds.TouchingBuildings, House, Part.Floor, "touches " + Neighbor.DisplayName, Part);
                    ListIssues[ListIssues.Count - 1].Neighbor = Neighbor;
                }
            }
        }

        bool HasTouchingIssue(Structure House, Structure Neighbor)
        {
            foreach (MapIssue FoundIssue in ListIssues)
            {
                if (FoundIssue.Neighbor == House && FoundIssue.House == Neighbor)
                {
                    return true;
                }
            }
            return false;
        }

        // The first wall or roof of the house that runs into one of its neighbor, or null.
        public static BuildingItem GetTouchingPart(Structure House, Structure Neighbor)
        {
            Vector3 Shift = new Vector3(Convert.ToSingle(Neighbor.OriginX - House.OriginX), Convert.ToSingle(Neighbor.OriginY - House.OriginY), 0f);
            foreach (BuildingItem Part in House.Buildings)
            {
                if (!IsShell(Part.Kind))
                {
                    continue;
                }
                BoxVolume PartBox = Part.Body;
                PartBox.Width = Math.Max(1f, PartBox.Width - TouchTolerance);
                PartBox.Length = Math.Max(1f, PartBox.Length - TouchTolerance);
                foreach (BuildingItem OtherPart in Neighbor.Buildings)
                {
                    if (!IsShell(OtherPart.Kind))
                    {
                        continue;
                    }
                    BoxVolume OtherBox = OtherPart.Body;
                    OtherBox.Position += Shift;
                    bool IsLevel = OtherBox.Position.Z < PartBox.Position.Z + PartBox.Height - TouchTolerance && OtherBox.Position.Z + OtherBox.Height > PartBox.Position.Z + TouchTolerance;
                    if (IsLevel && PartBox.FootprintOverlaps(OtherBox))
                    {
                        return Part;
                    }
                }
            }
            return null;
        }

        static bool IsShell(BuildingKind Kind)
        {
            return Kind == BuildingKind.Wall || Kind == BuildingKind.FlimsyWall || Kind == BuildingKind.Window || Kind == BuildingKind.Door || Kind == BuildingKind.Roof;
        }

        // Props with nothing under them, wall, beam and hanging props left without their support, missing model files and names the build
        // catalog does not know. House is null for loose props, which come without their buildings, so their mounts are not checked.
        void CheckProps(Structure House, MapInfo Chunk, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            float Tile = MapCursor.TileOf(null);
            if (Chunk != null && Chunk.MapMapContainer != null)
            {
                Tile = MapCursor.TileOf(Chunk.MapMapContainer.ActiveMap);
            }
            foreach (FurnitureItem Prop in Furniture)
            {
                CheckModel(House, Chunk, Prop, Prop);
                CheckPropFiles(House, Chunk, Prop);
                if (Prop.Kind == BoxKind.DoorLeaf || string.IsNullOrEmpty(Prop.Interaction))
                {
                    continue;
                }
                CatalogItem Card = BuildCatalog.Find(Prop.Interaction);
                if (Card == null)
                {
                    // Generated buildings give light and work without a card.
                    if (Prop.Interaction == FurnitureItem.LampName || Prop.Interaction == WorkJob.CookingCounter)
                    {
                        continue;
                    }
                    AddPieceIssue(MapIssue.Kinds.UnknownCatalog, House, Chunk, Prop, Prop, Prop.Interaction + " is not in the build catalog");
                }
                else if (Card.Rule == PlaceRule.Surface)
                {
                    if (BuildPlan.SupportingFurniture(Prop, Furniture) == null && !IsOnTopOfAny(Prop, Furniture, Buildings))
                    {
                        AddPieceIssue(MapIssue.Kinds.UnsupportedProp, House, Chunk, Prop, Prop, Prop.Interaction + " has no surface under it");
                    }
                }
                else if ((Card.Rule == PlaceRule.Floor || Card.Rule == PlaceRule.Ceiling) && !BuildPlan.FurnitureSupported(Prop, Buildings))
                {
                    AddPieceIssue(MapIssue.Kinds.UnsupportedProp, House, Chunk, Prop, Prop, Prop.Interaction + " has no floor under it");
                }
                else if (Buildings != null && Card.Rule == PlaceRule.Wall && !IsOnAnyWall(Prop, Card, Buildings))
                {
                    AddPieceIssue(MapIssue.Kinds.UnsupportedProp, House, Chunk, Prop, Prop, Prop.Interaction + " is not on a wall");
                }
                else if (Buildings != null && Card.Rule == PlaceRule.BeamCorner && !IsOnAnyBeamCorner(Prop, Buildings))
                {
                    AddPieceIssue(MapIssue.Kinds.UnsupportedProp, House, Chunk, Prop, Prop, Prop.Interaction + " is not on a beam corner");
                }
                else if (Buildings != null && Card.Rule == PlaceRule.Hanging && !IsHung(Prop, Card, Furniture, Buildings, Tile))
                {
                    AddPieceIssue(MapIssue.Kinds.UnsupportedProp, House, Chunk, Prop, Prop, Prop.Interaction + " hangs from nothing");
                }
            }
        }

        // Whether the prop stands on something that is not made to hold it, such as a lantern on a crate or on a low wall. Loose props come without buildings.
        public static bool IsOnTopOfAny(FurnitureItem Prop, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            foreach (FurnitureItem Support in Furniture)
            {
                if (Support != Prop && Support.Kind != BoxKind.DoorLeaf && IsOnTop(Prop, Support))
                {
                    return true;
                }
            }
            if (Buildings != null)
            {
                foreach (BuildingItem Support in Buildings)
                {
                    if (IsOnTop(Prop, Support))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        static bool IsOnTop(FurnitureItem Prop, PlacedPiece Support)
        {
            const float Tolerance = 2f;
            return Math.Abs(Support.Position.Z + Support.Height - Prop.Position.Z) <= Tolerance && Support.FootprintContains(Prop.Position.X, Prop.Position.Y);
        }

        // Whether a wall or window holds the prop, by the test the scene editor uses to carry it with its wall.
        public static bool IsOnAnyWall(FurnitureItem Prop, CatalogItem Card, IList<BuildingItem> Buildings)
        {
            foreach (BuildingItem Wall in Buildings)
            {
                if (BuildPlan.AttachedToWall(Prop, Card, Wall))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsOnAnyBeamCorner(FurnitureItem Prop, IList<BuildingItem> Buildings)
        {
            foreach (BuildingItem Beam in Buildings)
            {
                if (WallPlan.IsBarBeam(Beam) && BuildPlan.BeamCornerOn(Prop, Beam))
                {
                    return true;
                }
            }
            return false;
        }

        // A sign hangs from two chains. A chain or fitting hangs from a beam, an upper floor or the chain above it, and a lantern from a chain.
        public static bool IsHung(FurnitureItem Prop, CatalogItem Card, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, float Tile)
        {
            if (Card.Hanging.Kind == HangingKinds.Sign)
            {
                FurnitureItem FirstChain;
                FurnitureItem SecondChain;
                HangingChains.SignSupports(Prop, Furniture, out FirstChain, out SecondChain);
                return FirstChain != null && SecondChain != null && FirstChain != SecondChain;
            }
            if (HangingChains.CrownSupport(Prop, Tile, Buildings) != null)
            {
                return true;
            }
            foreach (FurnitureItem UpperChain in Furniture)
            {
                if (UpperChain != Prop && HangingChains.AttachedTo(UpperChain, Prop))
                {
                    return true;
                }
            }
            return false;
        }

        void CheckModel(Structure House, MapInfo Chunk, PlacedPiece Piece, FurnitureItem LooseProp)
        {
            if (string.IsNullOrEmpty(Piece.Model))
            {
                return;
            }
            bool Found;
            if (!DicFoundByModel.TryGetValue(Piece.Model, out Found))
            {
                Found = File.Exists(Piece.Model);
                DicFoundByModel.Add(Piece.Model, Found);
            }
            if (!Found)
            {
                AddPieceIssue(MapIssue.Kinds.MissingModel, House, Chunk, Piece, LooseProp, Path.GetFileName(Piece.Model) + " is missing");
            }
        }

        // The fire and smoke animations the prop plays and the sound it loops.
        void CheckPropFiles(Structure House, MapInfo Chunk, FurnitureItem Prop)
        {
            CheckEffect(House, Chunk, Prop, Prop, BuildingDependencies.GetFireAnimation(Prop));
            CheckEffect(House, Chunk, Prop, Prop, ChimneySmoke.GetSmokeAnimation(Prop.Model));
            if (Prop.HasSound() && !HasDependency(Prop.SoundFile))
            {
                AddPieceIssue(MapIssue.Kinds.MissingSound, House, Chunk, Prop, Prop, Path.GetFileName(Prop.SoundFile) + " is missing");
            }
        }

        void CheckEffect(Structure House, MapInfo Chunk, PlacedPiece Piece, FurnitureItem LooseProp, string AnimationName)
        {
            if (!string.IsNullOrEmpty(AnimationName) && !HasDependency(TavernEffects.GetAnimationFile(AnimationName)))
            {
                AddPieceIssue(MapIssue.Kinds.MissingEffect, House, Chunk, Piece, LooseProp, Path.GetFileName(TavernEffects.GetAnimationFile(AnimationName)) + " is missing");
            }
        }

        bool HasDependency(string FilePath)
        {
            bool Found;
            if (!DicFoundByDependency.TryGetValue(FilePath, out Found))
            {
                Found = File.Exists(BuildingDependencies.GetLocalPath(BuildingDependencies.GetRelativePath(FilePath)));
                DicFoundByDependency.Add(FilePath, Found);
            }
            return Found;
        }

        void AddHouseIssue(MapIssue.Kinds Kind, Structure House, int Storey, string Text, PlacedPiece Piece)
        {
            Vector3 Local = Vector3.Zero;
            if (Piece != null)
            {
                Local = Piece.Position + Vector3.UnitZ * Piece.Height * .5f;
            }
            else if (House.Lot != null)
            {
                Local = new Vector3(Convert.ToSingle(House.Lot.OriginX + House.Lot.Door.X - House.OriginX), Convert.ToSingle(House.Lot.OriginY + House.Lot.Door.Y - House.OriginY), House.Lot.Door.Z);
            }
            AddPlaceIssue(Kind, House, Storey, Text, Piece, Local);
        }

        // Local is the place to look at, in the frame of the building.
        void AddPlaceIssue(MapIssue.Kinds Kind, Structure House, int Storey, string Text, PlacedPiece Piece, Vector3 Local)
        {
            int Floor = Storey;
            if (Piece != null)
            {
                Floor = Piece.Floor;
            }
            Vector3 World = new Vector3(Convert.ToSingle(House.OriginX + Local.X), Convert.ToSingle(House.OriginY + Local.Y), Local.Z);
            string Label = House.DisplayName + ", " + InteriorSurvey.GetFloorName(Storey) + ": " + Text;
            ListIssues.Add(new MapIssue(Kind, Label, House, null, Piece, null, World, Floor));
        }

        void AddPieceIssue(MapIssue.Kinds Kind, Structure House, MapInfo Chunk, PlacedPiece Piece, FurnitureItem LooseProp, string Text)
        {
            Vector3 Center = Piece.Position + Vector3.UnitZ * Piece.Height * .5f;
            if (House != null)
            {
                Vector3 World = new Vector3(Convert.ToSingle(House.OriginX + Center.X), Convert.ToSingle(House.OriginY + Center.Y), Center.Z);
                ListIssues.Add(new MapIssue(Kind, House.DisplayName + ": " + Text, House, null, Piece, null, World, Piece.Floor));
                return;
            }
            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            Vector3 Ground = new Vector3(Corner.X + Center.X, Corner.Z + Center.Y, Center.Z);
            string Label = "Ground " + Chunk.ChunkX + "," + Chunk.ChunkZ + ": " + Text;
            ListIssues.Add(new MapIssue(Kind, Label, null, Chunk, Piece, LooseProp, Ground, Piece.Floor));
        }

        public string GetSummary()
        {
            if (IsScanning())
            {
                return "Checking " + Math.Min(ScannedHouses, TotalHouses) + "/" + TotalHouses + " buildings, " + ListIssues.Count + " issues so far";
            }
            return ListIssues.Count + " issues in " + DicSignatureByHouse.Count + " buildings and " + ScannedChunks + " loaded chunks";
        }

        public string GetIssueDetails()
        {
            if (SelectedIssue == null)
            {
                return "Pick an issue to frame its piece and floor, loading its chunk when it is far. Loose props of unloaded chunks are not checked.";
            }
            return MapIssue.GetKindName(SelectedIssue.Kind) + ". " + SelectedIssue.Text + ".";
        }

        public void Scroll(int Step, int Rows)
        {
            FirstRow = Math.Clamp(FirstRow + Step * Rows, 0, Math.Max(0, Filter.ListShownIssues.Count - Rows));
        }

        public void ScrollTests(int Step, int Rows, int Count)
        {
            FirstTestRow = Math.Clamp(FirstTestRow + Step * Rows, 0, Math.Max(0, Count - Rows));
        }

        static Vector3 WorldToRender(Vector3 World)
        {
            return new Vector3(World.X, World.Z, World.Y);
        }

        // A ring on each issue the filter shows, the selected one larger with its text.
        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            foreach (MapIssue Issue in Filter.ListShownIssues)
            {
                if (Issue.LogicNode >= 0)
                {
                    continue;
                }
                if (Issue == SelectedIssue)
                {
                    Ring.Draw(Batch, WorldToRender(Issue.WorldPoint), 24f, Color.Cyan);
                    Ring.DrawLabel(Batch, WorldToRender(Issue.WorldPoint) + new Vector3(0f, 32f, 0f), MapIssue.GetKindName(Issue.Kind), Color.Cyan);
                }
                else
                {
                    Ring.Draw(Batch, WorldToRender(Issue.WorldPoint), 10f, Color.OrangeRed);
                }
            }
        }
    }
}
