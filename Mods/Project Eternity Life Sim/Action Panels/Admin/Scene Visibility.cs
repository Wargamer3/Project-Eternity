using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SceneVisibility
    {
        readonly HashSet<PlacedPiece> Hidden;
        readonly HashSet<PlacedPiece> Isolated;
        readonly HashSet<Structure> Held;
        readonly HashSet<PlacedPiece> LockedPieces;
        readonly HashSet<int> LockedShellIds;
        readonly HashSet<Structure> LockedPieceHouses;
        readonly HashSet<MapInfo> LockedPieceChunks;

        Dictionary<long, MapInfo> LockWorldChunks;

        internal bool HasLocks
        {
            get { return LockedPieces.Count > 0 || LockedShellIds.Count > 0; }
        }

        internal bool CutFloors = true;
        internal PropReplacement Replacement;

        internal SceneVisibility()
        {
            Hidden = new HashSet<PlacedPiece>();
            Isolated = new HashSet<PlacedPiece>();
            Held = new HashSet<Structure>();
            LockedPieces = new HashSet<PlacedPiece>();
            LockedShellIds = new HashSet<int>();
            LockedPieceHouses = new HashSet<Structure>();
            LockedPieceChunks = new HashSet<MapInfo>();
        }

        internal bool ShellLocked(Structure House)
        {
            return House != null && LockedShellIds.Contains(House.Id);
        }

        internal bool IsLocked(PlacedPiece Piece)
        {
            return LockedPieces.Contains(Piece) || (Piece is BuildingItem || Piece is FurnitureItem { Kind: BoxKind.DoorLeaf }) && ShellLocked(Piece.Structure);
        }

        internal void SetShellLock(Structure House, bool Locked)
        {
            if (Locked)
            {
                LockWorldChunks = WorldStream.ByCoord;
                LockedShellIds.Add(House.Id);
            }
            else
            {
                LockedShellIds.Remove(House.Id);
            }
        }

        internal void LockSelection(Dictionary<PlacedPiece, MapInfo> Selection)
        {
            LockWorldChunks = WorldStream.ByCoord;
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Selection)
            {
                if (!LockedPieces.Add(Entry.Key))
                {
                    continue;
                }
                Structure House = Entry.Key.Structure;
                MapInfo Storage = Entry.Value;
                if (House != null)
                {
                    if (LockedPieceHouses.Add(House))
                    {
                        House.EditorViewCount++;
                    }
                    if (!House.StorageChunkX.HasValue || !House.StorageChunkZ.HasValue)
                    {
                        continue;
                    }
                    WorldStream.ByCoord.TryGetValue(WorldStream.Key(House.StorageChunkX.Value, House.StorageChunkZ.Value), out Storage);
                }
                if (Storage != null && LockedPieceChunks.Add(Storage))
                {
                    Storage.EditorPropViews++;
                }
            }
        }

        internal void ClearLocksFromPreviousWorld()
        {
            if (LockWorldChunks != null && LockWorldChunks != WorldStream.ByCoord)
            {
                UnlockAll();
            }
        }

        internal void UnlockAll()
        {
            foreach (Structure House in LockedPieceHouses)
            {
                House.EditorViewCount--;
            }
            foreach (MapInfo Chunk in LockedPieceChunks)
            {
                Chunk.EditorPropViews--;
            }
            LockedPieceHouses.Clear();
            LockedPieceChunks.Clear();
            LockWorldChunks = null;
            LockedPieces.Clear();
            LockedShellIds.Clear();
        }

        internal void SetReplacement(PropReplacement Choice)
        {
            if (Replacement != null)
            {
                Replacement.Release();
            }
            Replacement = Choice;
        }

        internal bool Shows(PlacedPiece Piece)
        {
            return !Hidden.Contains(Piece) && (Isolated.Count == 0 || Isolated.Contains(Piece));
        }

        internal bool ShowsProxy(Structure House)
        {
            if (Isolated.Count > 0)
            {
                return false;
            }
            return !Held.Contains(House) && (Replacement == null || !Replacement.HeldBuildings.Contains(House));
        }

        internal void Hide(Dictionary<PlacedPiece, MapInfo> Selection)
        {
            Hidden.UnionWith(Selection.Keys);
            Hold(Selection.Keys);
        }

        internal void Isolate(Dictionary<PlacedPiece, MapInfo> Selection)
        {
            Release();
            Isolated.Clear();
            Isolated.UnionWith(Selection.Keys);
            Hold(Hidden);
            Hold(Isolated);
        }

        void Hold(IEnumerable<PlacedPiece> Pieces)
        {
            foreach (PlacedPiece Piece in Pieces)
            {
                if (Piece.Structure != null && Held.Add(Piece.Structure))
                {
                    Piece.Structure.EditorViewCount++;
                }
            }
        }

        void Release()
        {
            foreach (Structure House in Held)
            {
                House.EditorViewCount--;
            }
            Held.Clear();
        }

        internal void IncludeEditedStructures(List<Structure> Detailed)
        {
            if (Replacement != null)
            {
                foreach (Structure House in Replacement.HeldBuildings)
                {
                    if (House.Alive && !Detailed.Contains(House))
                    {
                        Detailed.Add(House);
                    }
                }
            }
            foreach (Structure House in Held)
            {
                if (House.Alive && !Detailed.Contains(House))
                {
                    Detailed.Add(House);
                }
            }
        }

        internal void Reveal(PlacedPiece Piece)
        {
            if (Shows(Piece))
            {
                return;
            }
            Hidden.Remove(Piece);
            if (Isolated.Count > 0)
            {
                Isolated.Add(Piece);
            }
            Release();
            Hold(Hidden);
            Hold(Isolated);
        }

        internal void ShowAll()
        {
            Release();
            Hidden.Clear();
            Isolated.Clear();
            CutFloors = false;
        }
    }
}
