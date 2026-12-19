using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PropLocation
    {
        internal readonly int House, Landmark, Room, Index;
        internal readonly Point Cell;
        internal readonly FurnitureItem AtStart;
        internal FurnitureItem Live, Preview;
        internal MapInfo Chunk;
        readonly Guid SavedId, CatalogId;
        internal bool Included;

        internal PropLocation(MapInfo Map, Structure Building, int Landmark, int Room, int Index, FurnitureItem Piece)
        {
            House = -1;
            Cell = new Point(Map.ChunkX, Map.ChunkZ);
            if (Building != null)
            {
                House = Building.Id;
                if (Building.StorageChunkX.HasValue && Building.StorageChunkZ.HasValue)
                {
                    Cell = new Point(Building.StorageChunkX.Value, Building.StorageChunkZ.Value);
                }
                else
                {
                    float Size = WorldStream.Slot.ChunkSize;
                    Cell = new Point(Convert.ToInt32(Math.Floor(Building.OriginX / Size)), Convert.ToInt32(Math.Floor(Building.OriginY / Size)));
                }
            }
            this.Landmark = Landmark;
            this.Room = Room;
            this.Index = Index;
            SavedId = Piece.PlaytestId;
            CatalogId = Piece.CatalogMemberId;
            if (Map.Structures == WorldStream.Structures)
            {
                Live = Piece;
            }
            AtStart = (FurnitureItem)CatalogLayout.Clone(Piece);
        }

        internal bool Bind(FurnitureItem Expected)
        {
            Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
            IList<FurnitureItem> Pieces = Chunk.LooseFurniture;
            if (House >= 0)
            {
                Structure Building = WorldStream.Structures.Find(House);
                if (Building == null || !Building.Alive)
                {
                    return false;
                }
                StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, Building);
                Pieces = Building.Furniture;
            }
            else if (Landmark >= 0)
            {
                if (Landmark >= Chunk.Landmarks.Count || Room >= Chunk.Landmarks[Landmark].Rooms.Count)
                {
                    return false;
                }
                RoomHeader Header = Chunk.Landmarks[Landmark].Rooms[Room];
                ChunkFile.LoadRoomFurniture(WorldStream.Slot, Chunk, Header);
                Pieces = Header.Props;
            }
            if (Live != null && Pieces.Contains(Live))
            {
                return CatalogLayout.Same(Live, Expected);
            }
            Guid Id = SavedId;
            if (Live != null && Live.PlaytestId != Guid.Empty)
            {
                Id = Live.PlaytestId;
            }
            if (Id != Guid.Empty || CatalogId != Guid.Empty)
            {
                foreach (FurnitureItem Piece in Pieces)
                {
                    if (Id != Guid.Empty && Piece.PlaytestId == Id || Id == Guid.Empty && Piece.CatalogMemberId == CatalogId)
                    {
                        Live = Piece;
                        return CatalogLayout.Same(Live, Expected);
                    }
                }
                return false;
            }
            if (Index >= 0 && Index < Pieces.Count && CatalogLayout.Same(Pieces[Index], Expected))
            {
                Live = Pieces[Index];
                return true;
            }
            FurnitureItem Located = null;
            foreach (FurnitureItem Piece in Pieces)
            {
                if (CatalogLayout.Same(Piece, Expected))
                {
                    if (Located != null)
                    {
                        return false;
                    }
                    Located = Piece;
                }
            }
            Live = Located;
            return Live != null;
        }

        internal string Label()
        {
            string Owner = "Ground " + Cell.X + "," + Cell.Y;
            if (House >= 0)
            {
                Owner = "Building " + House;
            }
            return Owner + " / F" + AtStart.Floor + " / " + AtStart.Position.X.ToString("0.#") + ", " + AtStart.Position.Y.ToString("0.#");
        }
    }

    internal sealed class PropReplacement
    {
        internal enum Scopes { Single, Floor, Building, Map }
        internal readonly FurnitureItem Original;
        internal readonly Structure Building;
        internal readonly MapInfo Chunk;
        internal readonly List<CatalogItem> ListChoices;
        internal readonly List<PropLocation> ListLocations;
        internal readonly Dictionary<FurnitureItem, FurnitureItem> DicPreview;
        internal readonly HashSet<Structure> HeldBuildings;
        readonly SceneVisibility Visibility;
        readonly HashSet<MapInfo> HeldChunks;
        readonly HashSet<int> SeenBuildings;
        readonly HashSet<FurnitureItem> PriorSelection;
        readonly Queue<Point> Cells;
        readonly Queue<Structure> Houses;
        readonly PropLocation Anchor;
        internal CatalogItem Chosen;
        internal FurnitureItem Preview;
        internal Scopes Scope;
        internal string Search = "", Message = "";
        internal int First, FirstLocation, IncludedCount;
        internal bool SeatsOnly, Searching, Failed;
        internal bool Scanning { get { return Cells.Count + Houses.Count > 0; } }

        internal PropReplacement(FurnitureItem Original, MapInfo Chunk, SceneVisibility Visibility = null)
        {
            this.Visibility = Visibility;
            this.Original = Original;
            Building = Original.Structure;
            this.Chunk = Chunk;
            ListLocations = new List<PropLocation>();
            ListChoices = new List<CatalogItem>();
            DicPreview = new Dictionary<FurnitureItem, FurnitureItem>();
            HeldBuildings = new HashSet<Structure>();
            HeldChunks = new HashSet<MapInfo>();
            SeenBuildings = new HashSet<int>();
            PriorSelection = new HashSet<FurnitureItem>();
            Cells = new Queue<Point>();
            Houses = new Queue<Structure>();
            int Landmark = -1, Room = -1;
            IList<FurnitureItem> Pieces = Chunk.LooseFurniture;
            if (Building != null)
            {
                Pieces = Building.Furniture;
            }
            else if (Original.RoomProp)
            {
                for (int L = 0; L < Chunk.Landmarks.Count; L++)
                {
                    for (int R = 0; R < Chunk.Landmarks[L].Rooms.Count; R++)
                    {
                        RoomHeader Header = Chunk.Landmarks[L].Rooms[R];
                        if (Header.Props.Contains(Original))
                        {
                            Landmark = L;
                            Room = R;
                            Pieces = Header.Props;
                        }
                    }
                }
            }
            Anchor = new PropLocation(Chunk, Building, Landmark, Room, Pieces.IndexOf(Original), Original);
            CatalogItem Card = BuildCatalog.Find(Original.Interaction);
            SeatsOnly = Card != null && Card.Seat;
            Filter();
            ChangeScope(Scopes.Single);
        }

        internal void Release()
        {
            foreach (MapInfo Map in HeldChunks)
            {
                Map.EditorPropViews--;
            }
            foreach (Structure House in HeldBuildings)
            {
                House.EditorViewCount--;
            }
            HeldChunks.Clear();
            HeldBuildings.Clear();
        }

        void Hold(PropLocation Location)
        {
            if (HeldChunks.Add(Location.Chunk))
            {
                Location.Chunk.EditorPropViews++;
            }
            Structure House = Location.Live.Structure;
            if (House != null && HeldBuildings.Add(House))
            {
                House.EditorViewCount++;
            }
        }

        internal void ChangeScope(Scopes NewScope)
        {
            PriorSelection.Clear();
            foreach (PropLocation Location in ListLocations)
            {
                if (Location.Included)
                {
                    PriorSelection.Add(Location.Live);
                }
            }
            bool IncludeAnchor = ListLocations.Count == 0 || Anchor.Included;
            Release();
            Scope = NewScope;
            DicPreview.Clear();
            Cells.Clear();
            Houses.Clear();
            SeenBuildings.Clear();
            ListLocations.Clear();
            ListLocations.Add(Anchor);
            Anchor.Chunk = Chunk;
            Hold(Anchor);
            Anchor.Included = IncludeAnchor;
            IncludedCount = Convert.ToInt32(IncludeAnchor);
            FirstLocation = 0;
            Failed = false;
            Message = "";
            UpdatePreview(Anchor);
            if (Scope == Scopes.Single)
            {
                return;
            }
            if (Scope != Scopes.Map)
            {
                if (Building != null)
                {
                    Gather(Chunk, Building, Building.Furniture, -1, -1);
                }
                else
                {
                    GatherGround(Chunk);
                }
                return;
            }
            HashSet<Point> Seen = new HashSet<Point>();
            foreach (MapInfo Map in WorldStream.ByCoord.Values)
            {
                if (Map.BodyReady)
                {
                    Seen.Add(new Point(Map.ChunkX, Map.ChunkZ));
                }
            }
            foreach (string FileName in Directory.EnumerateFiles(WorldStream.Slot.ChunkFolder, "*.bin"))
            {
                string[] Coords = Path.GetFileNameWithoutExtension(FileName).Split('_');
                if (Coords.Length == 2 && int.TryParse(Coords[0], out int X) && int.TryParse(Coords[1], out int Z))
                {
                    Seen.Add(new Point(X, Z));
                }
            }
            foreach (Point Cell in Seen)
            {
                Cells.Enqueue(Cell);
            }
            foreach (Structure House in WorldStream.Structures.Structures)
            {
                if (House.Alive)
                {
                    Houses.Enqueue(House);
                }
            }
        }

        internal void ScanFrame()
        {
            Stopwatch Clock = Stopwatch.StartNew();
            try
            {
                while (Scanning && Clock.ElapsedMilliseconds < 6)
                {
                    if (Houses.Count > 0)
                    {
                        Structure House = Houses.Dequeue();
                        if (House.Alive && SeenBuildings.Add(House.Id))
                        {
                            StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, House);
                            Gather(Chunk, House, House.Furniture, -1, -1);
                        }
                        continue;
                    }
                    Point Cell = Cells.Dequeue();
                    if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Cell.X, Cell.Y), out MapInfo Map) || !Map.BodyReady)
                    {
                        Map = ChunkFile.ReadPropIndex(WorldStream.Slot, Cell);
                    }
                    GatherGround(Map);
                    if (Map.Structures != null)
                    {
                        foreach (Structure House in Map.Structures.Structures)
                        {
                            if (House.StorageChunkX == Cell.X && House.StorageChunkZ == Cell.Y && SeenBuildings.Add(House.Id))
                            {
                                Gather(Map, House, House.Furniture, -1, -1);
                            }
                        }
                    }
                }
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is InvalidDataException)
            {
                Failed = true;
                Cells.Clear();
                Houses.Clear();
                Message = "Search incomplete. " + Error.Message;
            }
        }

        void GatherGround(MapInfo Map)
        {
            Gather(Map, null, Map.LooseFurniture, -1, -1);
            for (int L = 0; Map.Landmarks != null && L < Map.Landmarks.Count; L++)
            {
                for (int R = 0; R < Map.Landmarks[L].Rooms.Count; R++)
                {
                    RoomHeader Header = Map.Landmarks[L].Rooms[R];
                    ChunkFile.LoadRoomFurniture(WorldStream.Slot, Map, Header);
                    Gather(Map, null, Header.Props, L, R);
                }
            }
        }

        void Gather(MapInfo Map, Structure House, IList<FurnitureItem> Pieces, int Landmark, int Room)
        {
            for (int P = 0; P < Pieces.Count; P++)
            {
                FurnitureItem Piece = Pieces[P];
                if (Piece == Original || Piece.RoomProp && Room < 0 || Scope == Scopes.Floor && Piece.Floor != Original.Floor || Visibility != null && Visibility.IsLocked(Piece))
                {
                    continue;
                }
                if (Piece.Interaction == Original.Interaction && Piece.Model == Original.Model)
                {
                    PropLocation Location = new PropLocation(Map, House, Landmark, Room, P, Piece);
                    ListLocations.Add(Location);
                    if (PriorSelection.Contains(Piece))
                    {
                        Include(Location, true);
                    }
                }
            }
        }

        internal void Include(PropLocation Location, bool Value)
        {
            if (Location.Included == Value)
            {
                return;
            }
            if (Value)
            {
                if (!Location.Bind(Location.AtStart))
                {
                    Message = "This prop changed. Search again.";
                    return;
                }
                if (Visibility != null && Visibility.IsLocked(Location.Live))
                {
                    Message = "This prop is locked in Scene.";
                    return;
                }
                Hold(Location);
                IncludedCount++;
            }
            else
            {
                DicPreview.Remove(Location.Live);
                IncludedCount--;
            }
            Location.Included = Value;
            UpdatePreview(Location);
        }

        void UpdatePreview(PropLocation Location)
        {
            Location.Preview = null;
            if (Chosen != null && Location.Included)
            {
                FurnitureItem Piece = Location.AtStart;
                float Tile = MapCursor.TileOf(Location.Chunk.MapMapContainer.ActiveMap);
                Location.Preview = BuildPlan.MakeFurniture(Chosen.Name, Piece.Position, Piece.Floor, false, Tile);
                Location.Preview.SetTransform(Piece.Position, Piece.Angle);
                Location.Preview.Structure = Location.Live.Structure;
                DicPreview[Location.Live] = Location.Preview;
            }
            if (Location == Anchor)
            {
                Preview = Location.Preview;
            }
        }
        internal void Filter()
        {
            First = 0;
            ListChoices.Clear();
            foreach (CatalogPage Page in BuildCatalog.Pages)
            {
                foreach (CatalogItem Item in BuildCatalog.In(Page))
                {
                    if ((!SeatsOnly || Item.Seat) && Item.Name.Contains(Search, StringComparison.OrdinalIgnoreCase))
                    {
                        ListChoices.Add(Item);
                    }
                }
            }
        }

        internal void Choose(int Index)
        {
            CatalogItem Item = ListChoices[Index];
            Chosen = Item;
            foreach (PropLocation Location in ListLocations)
            {
                UpdatePreview(Location);
            }
            Message = "Preview at the original position and facing.";
            CatalogItem Old = BuildCatalog.Find(Original.Interaction);
            if (Old != null && Old.Seat && !Item.Seat)
            {
                Message = "This prop has no seats. A sit step targeting it will fail if applied.";
            }
        }
    }

    internal sealed class ReplacePropEdit : WorldEdit
    {
        sealed class Change
        {
            internal PropLocation Location;
            internal FurnitureItem Expected, Next;
        }

        readonly List<Change> ListChanges;
        internal int Count { get { return ListChanges.Count; } }

        internal ReplacePropEdit(PropReplacement Choice)
            : base("replace " + Choice.IncludedCount + " " + Choice.Original.Interaction + " with " + Choice.Chosen.Name)
        {
            ListChanges = new List<Change>();
            foreach (PropLocation Location in Choice.ListLocations)
            {
                if (Location.Included && !CatalogLayout.Same(Location.AtStart, Location.Preview))
                {
                    ListChanges.Add(new Change { Location = Location, Expected = Location.AtStart, Next = (FurnitureItem)CatalogLayout.Clone(Location.Preview) });
                }
            }
        }

        internal override bool Switch()
        {
            foreach (Change Entry in ListChanges)
            {
                if (!Entry.Location.Bind(Entry.Expected))
                {
                    return false;
                }
            }
            HashSet<MapInfo> Chunks = new HashSet<MapInfo>();
            HashSet<Structure> Houses = new HashSet<Structure>();
            foreach (Change Entry in ListChanges)
            {
                FurnitureItem Original = Entry.Location.Live;
                FurnitureUse.ReleaseAll(Original);
                CatalogLayout.SetShape(Original, Entry.Next);
                Original.Open = Entry.Next.Open;
                Original.DoorSwing = Entry.Next.DoorSwing;
                Original.DeskOpening = Entry.Next.DeskOpening;
                if (Original.PlaytestId != Guid.Empty)
                {
                    foreach (SavedNpcPlaytest Test in WorldStream.Slot.Playtests)
                    {
                        Test.RenameFurniture(Original);
                    }
                }
                FurnitureItem Previous = Entry.Expected;
                Entry.Expected = Entry.Next;
                Entry.Next = Previous;
                if (Original.Structure != null)
                {
                    Houses.Add(Original.Structure);
                }
                Chunks.Add(Entry.Location.Chunk);
            }
            foreach (Structure House in Houses)
            {
                WorldStream.QueueWildStructureSave(House);
            }
            foreach (MapInfo Map in Chunks)
            {
                WorldStream.QueueChunkSave(Map);
                BuildingZones.Refresh(Map);
            }
            return true;
        }
    }
}
