using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Scene tab's list: the lots, buildings and loose props around the cursor's chunk as folding branches, with their pieces by
    // floor. A search opens every branch that holds a match; the player can still fold them. Back and forward return to earlier
    // searches, scroll positions and folds.
    internal sealed class SceneHierarchy
    {
        const string Loose = "Loose props";

        readonly SceneVisibility Visibility;
        // The type and floor the player chose in the Selection dialog; only matching pieces are listed.
        readonly SceneSelectionFilter Filter;
        // The piece each row shows, or null for branches and the other rows.
        readonly List<PlacedPiece> ListPieceByRow;
        readonly Dictionary<int, string> DicBranchByRow;
        readonly Dictionary<int, BuildingZone> DicLotByRow;
        readonly Dictionary<int, Structure> DicBuildingByRow;
        readonly HashSet<string> OpenBranches;
        // Branches the player folded while searching, which are open by default.
        readonly HashSet<string> ClosedSearchBranches;
        readonly List<SceneHierarchyView> ListBack;
        readonly List<SceneHierarchyView> ListForward;
        readonly List<Structure> ListNearbyGroups;
        // The views belong to one save; another one starts with none.
        WorldSlot HistorySlot;
        // The list as the player left the tab, shown again when they come back.
        internal SceneHierarchyView LastView;
        // The search being typed already added its starting view to Back.
        internal bool RecordedSearch;
        // The chunk the list was built around, so it is built again when the cursor leaves it.
        internal MapInfo ListedChunk;

        internal SceneHierarchy(SceneVisibility Visibility, SceneSelectionFilter Filter)
        {
            this.Visibility = Visibility;
            this.Filter = Filter;
            ListPieceByRow = new List<PlacedPiece>();
            DicBranchByRow = new Dictionary<int, string>();
            DicLotByRow = new Dictionary<int, BuildingZone>();
            DicBuildingByRow = new Dictionary<int, Structure>();
            OpenBranches = new HashSet<string>();
            ClosedSearchBranches = new HashSet<string>();
            ListBack = new List<SceneHierarchyView>();
            ListForward = new List<SceneHierarchyView>();
            ListNearbyGroups = new List<Structure>();
        }

        internal static string GetPieceName(PlacedPiece Piece)
        {
            if (Piece == null)
            {
                return "";
            }
            if (!string.IsNullOrEmpty(Piece.Interaction))
            {
                return Piece.Interaction;
            }
            if (!string.IsNullOrEmpty(Piece.Model))
            {
                return Path.GetFileNameWithoutExtension(Piece.Model);
            }
            return "Building piece";
        }

        internal static string GetFloorName(int Floor)
        {
            if (Floor == 0)
            {
                return "Ground floor";
            }
            if (Floor == 1)
            {
                return "Upstairs (floor 1)";
            }
            return "Floor " + Floor;
        }

        static string GetLotKey(BuildingZone Lot)
        {
            return "lot/" + Lot.Id;
        }

        static string GetBuildingKey(Structure House)
        {
            return "building/" + House.Id;
        }

        static bool IncludesSearch(string Path, string[] ArrayWords)
        {
            foreach (string Word in ArrayWords)
            {
                if (Path.IndexOf(Word, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }
            }
            return true;
        }

        // Starts over when another save was loaded, and forgets the rows of the last build.
        internal void Clear()
        {
            if (HistorySlot != WorldStream.Slot)
            {
                HistorySlot = WorldStream.Slot;
                ListBack.Clear();
                ListForward.Clear();
                OpenBranches.Clear();
                ClosedSearchBranches.Clear();
                LastView = null;
            }
            ListPieceByRow.Clear();
            DicBranchByRow.Clear();
            DicLotByRow.Clear();
            DicBuildingByRow.Clear();
        }

        internal void AddRow(List<string> ListRows, string Label, PlacedPiece Piece)
        {
            ListRows.Add(Label);
            ListPieceByRow.Add(Piece);
        }

        bool AddBranch(List<string> ListRows, string Key, string Label, string Indent, bool Searching)
        {
            bool Open = OpenBranches.Contains(Key);
            if (Searching)
            {
                Open = !ClosedSearchBranches.Contains(Key);
            }
            string Marker = "+ ";
            if (Open)
            {
                Marker = "- ";
            }
            DicBranchByRow.Add(ListRows.Count, Key);
            AddRow(ListRows, Indent + Marker + Label, null);
            return Open;
        }

        void IncludePiece(PlacedPiece Piece, string ParentPath, string[] ArrayWords, SortedDictionary<int, List<PlacedPiece>> DicPiecesByFloor)
        {
            if (!Visibility.Shows(Piece))
            {
                return;
            }
            if (ArrayWords.Length > 0)
            {
                string Category = " architecture ";
                if (Piece is FurnitureItem)
                {
                    Category = " furniture prop ";
                }
                string SearchedPath = ParentPath + " " + GetFloorName(Piece.Floor) + Category + GetPieceName(Piece);
                if (!IncludesSearch(SearchedPath, ArrayWords))
                {
                    return;
                }
            }
            List<PlacedPiece> ListFloorPieces;
            if (!DicPiecesByFloor.TryGetValue(Piece.Floor, out ListFloorPieces))
            {
                ListFloorPieces = new List<PlacedPiece>();
                DicPiecesByFloor.Add(Piece.Floor, ListFloorPieces);
            }
            ListFloorPieces.Add(Piece);
        }

        SortedDictionary<int, List<PlacedPiece>> GetPiecesByFloor(IList<FurnitureItem> ListFurniture, IList<BuildingItem> ListBuildings, string ParentPath, string[] ArrayWords)
        {
            SortedDictionary<int, List<PlacedPiece>> DicPiecesByFloor = new SortedDictionary<int, List<PlacedPiece>>();
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                if (Filter.IncludesFurniture(Furnishing))
                {
                    IncludePiece(Furnishing, ParentPath, ArrayWords, DicPiecesByFloor);
                }
            }
            foreach (BuildingItem Architecture in ListBuildings)
            {
                if (Filter.IncludesBuilding(Architecture))
                {
                    IncludePiece(Architecture, ParentPath, ArrayWords, DicPiecesByFloor);
                }
            }
            return DicPiecesByFloor;
        }

        void AddFloors(List<string> ListRows, SortedDictionary<int, List<PlacedPiece>> DicPiecesByFloor, string FloorParent, string Indent, bool Searching)
        {
            foreach (KeyValuePair<int, List<PlacedPiece>> FloorPieces in DicPiecesByFloor)
            {
                if (!AddBranch(ListRows, FloorParent + "/" + FloorPieces.Key, GetFloorName(FloorPieces.Key), Indent, Searching))
                {
                    continue;
                }
                foreach (PlacedPiece ListedPiece in FloorPieces.Value)
                {
                    string Label = GetPieceName(ListedPiece);
                    if (Visibility.IsLocked(ListedPiece))
                    {
                        Label = "[Locked] " + Label;
                    }
                    AddRow(ListRows, Indent + "    " + Label + "   /   " + ListedPiece.Position.X.ToString("0") + ", " + ListedPiece.Position.Y.ToString("0"), ListedPiece);
                }
            }
        }

        // Buildings are streamed without their pieces; the list reads them when it needs them.
        internal static bool LoadBuilding(Structure House)
        {
            if (!House.PiecesLoaded)
            {
                StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, House);
            }
            return House.PiecesLoaded;
        }

        void AddBuilding(List<string> ListRows, Structure House, BuildingZone Lot, string LotName, string[] ArrayWords)
        {
            bool Searching = ArrayWords.Length > 0;
            string BuildingName = "";
            string BuildingPath = LotName;
            string BuildingKey = "";
            string Indent = "";
            SortedDictionary<int, List<PlacedPiece>> DicPiecesByFloor = null;
            if (House != null && House.Alive)
            {
                BuildingName = House.DisplayName;
                BuildingPath += " " + BuildingName + " Building " + House.Id;
                BuildingKey = GetBuildingKey(House);
                if (Lot != null)
                {
                    Indent = "    ";
                }
                if (Searching && LoadBuilding(House))
                {
                    DicPiecesByFloor = GetPiecesByFloor(House.Furniture, House.Buildings, BuildingPath, ArrayWords);
                }
            }
            if (Searching && (DicPiecesByFloor == null || DicPiecesByFloor.Count == 0) && !IncludesSearch(BuildingPath, ArrayWords))
            {
                return;
            }
            if (Lot != null)
            {
                DicLotByRow.Add(ListRows.Count, Lot);
                if (House == null || !House.Alive)
                {
                    AddRow(ListRows, LotName, null);
                    return;
                }
                if (!AddBranch(ListRows, GetLotKey(Lot), LotName, "", Searching))
                {
                    return;
                }
            }
            DicBuildingByRow.Add(ListRows.Count, House);
            if (Visibility.ShellLocked(House))
            {
                BuildingName = "[Shell locked] " + BuildingName;
            }
            if (!AddBranch(ListRows, BuildingKey, BuildingName, Indent, Searching) || !House.PiecesLoaded)
            {
                return;
            }
            if (DicPiecesByFloor == null)
            {
                DicPiecesByFloor = GetPiecesByFloor(House.Furniture, House.Buildings, BuildingPath, ArrayWords);
            }
            AddFloors(ListRows, DicPiecesByFloor, BuildingKey, Indent + "    ", Searching);
        }

        // Lists the lots and buildings around the chunk, those of the open building and lot even when they are farther, then the
        // chunk's loose props.
        internal void Build(List<string> ListRows, string Search, MapInfo Chunk, Structure SceneHouse, BuildingZone SceneLot)
        {
            ListedChunk = Chunk;
            if (Chunk == null)
            {
                return;
            }
            string[] ArrayWords = Search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            float Pad = WorldStream.Slot.ChunkSize;
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            if (!StructureWorld.RectOf(Chunk, Pad, out MinX, out MinY, out MaxX, out MaxY))
            {
                return;
            }
            ListNearbyGroups.Clear();
            WorldStream.Structures.Around(Chunk, Pad, ListNearbyGroups);
            foreach (BuildingZone Lot in WorldStream.Lots.Lots)
            {
                double LotMinX;
                double LotMinY;
                double LotMaxX;
                double LotMaxY;
                Lot.Bounds(out LotMinX, out LotMinY, out LotMaxX, out LotMaxY);
                if (Lot != SceneLot && (SceneHouse == null || Lot != SceneHouse.Lot) && (LotMaxX < MinX || LotMaxY < MinY || LotMinX > MaxX || LotMinY > MaxY))
                {
                    continue;
                }
                string LotName = Lot.Name;
                if (string.IsNullOrWhiteSpace(LotName))
                {
                    LotName = "Lot " + Lot.Id;
                }
                AddBuilding(ListRows, Lot.Structure, Lot, LotName, ArrayWords);
            }
            if (SceneHouse != null && SceneHouse.Alive && !ListNearbyGroups.Contains(SceneHouse))
            {
                ListNearbyGroups.Add(SceneHouse);
            }
            foreach (Structure NearbyHouse in ListNearbyGroups)
            {
                if (NearbyHouse.Alive && NearbyHouse.Lot == null)
                {
                    AddBuilding(ListRows, NearbyHouse, null, "", ArrayWords);
                }
            }
            bool Searching = ArrayWords.Length > 0;
            SortedDictionary<int, List<PlacedPiece>> DicLooseByFloor = GetPiecesByFloor(Chunk.LooseFurniture, Chunk.LooseBuildings, Loose, ArrayWords);
            if (DicLooseByFloor.Count > 0 && AddBranch(ListRows, Loose, Loose, "", Searching))
            {
                AddFloors(ListRows, DicLooseByFloor, Loose, "    ", Searching);
            }
        }

        // Opens the branches down to the piece, so its row is listed.
        internal void Reveal(PlacedPiece Piece)
        {
            if (Piece == null)
            {
                return;
            }
            string Key = Loose;
            if (Piece.Structure != null)
            {
                Key = GetBuildingKey(Piece.Structure);
                if (Piece.Structure.Lot != null)
                {
                    string LotKey = GetLotKey(Piece.Structure.Lot);
                    OpenBranches.Add(LotKey);
                    ClosedSearchBranches.Remove(LotKey);
                }
            }
            OpenBranches.Add(Key);
            string FloorKey = Key + "/" + Piece.Floor;
            OpenBranches.Add(FloorKey);
            ClosedSearchBranches.Remove(Key);
            ClosedSearchBranches.Remove(FloorKey);
        }

        internal PlacedPiece GetPiece(int Row)
        {
            return ListPieceByRow[Row];
        }

        internal int IndexOf(PlacedPiece Piece)
        {
            return ListPieceByRow.IndexOf(Piece);
        }

        internal IList<PlacedPiece> GetPieceByRow()
        {
            return ListPieceByRow;
        }

        internal Structure GetBuildingAt(int Row)
        {
            Structure House;
            if (DicBuildingByRow.TryGetValue(Row, out House))
            {
                return House;
            }
            return null;
        }

        internal BuildingZone GetLotAt(int Row)
        {
            BuildingZone Lot;
            if (DicLotByRow.TryGetValue(Row, out Lot))
            {
                return Lot;
            }
            return null;
        }

        // Folds or unfolds the branch on the row. Returns false when the row is not a branch.
        internal bool ToggleBranchAt(int Row, string Search)
        {
            string Branch;
            if (!DicBranchByRow.TryGetValue(Row, out Branch))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(Search))
            {
                if (!ClosedSearchBranches.Remove(Branch))
                {
                    ClosedSearchBranches.Add(Branch);
                }
            }
            else if (!OpenBranches.Remove(Branch))
            {
                OpenBranches.Add(Branch);
            }
            return true;
        }

        // A new search opens every branch again.
        internal void ClearSearchFolds()
        {
            ClosedSearchBranches.Clear();
        }

        internal SceneHierarchyView GetView(string Search, int First)
        {
            return new SceneHierarchyView(Search, First, OpenBranches, ClosedSearchBranches);
        }

        // Keeps the view the player left so Back returns to it, unless nothing changed.
        internal void Remember(SceneHierarchyView Previous, string Search, int First)
        {
            if (Previous != null && !Previous.Shows(Search, First, OpenBranches, ClosedSearchBranches))
            {
                ListForward.Clear();
                ListBack.Add(Previous);
                if (ListBack.Count > 64)
                {
                    ListBack.RemoveAt(0);
                }
            }
        }

        internal void RestoreBranches(SceneHierarchyView View)
        {
            View.RestoreBranches(OpenBranches, ClosedSearchBranches);
        }

        internal bool CanGoBack()
        {
            return ListBack.Count > 0;
        }

        internal bool CanGoForward()
        {
            return ListForward.Count > 0;
        }

        // Moves the current view to the other list and returns the one to show.
        internal SceneHierarchyView GoBack(SceneHierarchyView Current)
        {
            return Browse(ListBack, ListForward, Current);
        }

        internal SceneHierarchyView GoForward(SceneHierarchyView Current)
        {
            return Browse(ListForward, ListBack, Current);
        }

        static SceneHierarchyView Browse(List<SceneHierarchyView> ListFrom, List<SceneHierarchyView> ListTo, SceneHierarchyView Current)
        {
            ListTo.Add(Current);
            SceneHierarchyView Shown = ListFrom[ListFrom.Count - 1];
            ListFrom.RemoveAt(ListFrom.Count - 1);
            return Shown;
        }

        // The view kept when leaving the tab belongs to the save it was made in.
        internal bool HasLastView()
        {
            return LastView != null && HistorySlot == WorldStream.Slot;
        }
    }
}
