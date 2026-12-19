using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ArchitecturePlacementEdit : WorldEdit
    {
        readonly MapInfo.PieceSelection Initial;
        readonly PlaySession EditingPlayer;
        BuildResult Next;
        bool FirstPlacement;
        bool RemovedStructure;

        internal ArchitecturePlacementEdit(string Name, MapInfo.PieceSelection Selection, BuildResult Placement, PlaySession EditingPlayer = null, bool AlignWithGround = true)
            : base(Name)
        {
            FirstPlacement = AlignWithGround;
            Initial = Selection;
            Next = Placement;
            this.EditingPlayer = EditingPlayer;
        }

        internal override bool Switch()
        {
            MapInfo Chunk = Initial.Chunk;
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ), out MapInfo Loaded) || Loaded != Chunk)
            {
                return false;
            }
            MapInfo.PieceSelection Selection = Initial;
            if (Initial.Lot != null)
            {
                Structure Home = Initial.Lot.Structure;
                if (Home == null && RemovedStructure && WorldStream.Lots.Find(Initial.Lot.Id) == Initial.Lot)
                {
                    Home = Initial.Structure;
                    WorldStream.Structures.ReturnLotHouse(Home);
                }
                if (Home == null || !Home.Alive || !Home.PiecesLoaded || Home.Id != Initial.Structure.Id)
                {
                    return false;
                }
                Selection = new MapInfo.PieceSelection(Chunk, Initial.Lot, Home, Home.Furniture, Home.Buildings, Initial.Point);
            }
            else if (Initial.Structure != null)
            {
                Structure Current = null;
                foreach (Structure Group in WorldStream.Structures.Structures)
                {
                    if (Group.Id == Initial.Structure.Id)
                    {
                        Current = Group;
                        break;
                    }
                }
                if (Current == null && RemovedStructure && Initial.Structure.StorageChunkX.HasValue && Initial.Structure.StorageChunkZ.HasValue)
                {
                    MapInfo Home = WorldStream.ChunkAt(Initial.Structure.StorageChunkX.Value, Initial.Structure.StorageChunkZ.Value, true);
                    Current = WorldStream.Structures.RestoreWild(Initial.Structure.Id, Home, Initial.Structure.OriginX, Initial.Structure.OriginY, new List<BuildingItem>(), new List<FurnitureItem>());
                }
                if (Current == null || !Current.PiecesLoaded)
                {
                    return false;
                }
                Selection = new MapInfo.PieceSelection(Chunk, null, Current, Current.Furniture, Current.Buildings, Initial.Point);
            }
            foreach (FurnitureItem Piece in Next.RemoveFurniture)
            {
                if (!Selection.Furniture.Contains(Piece))
                {
                    return false;
                }
            }
            foreach (BuildingItem Piece in Next.RemoveBuilding)
            {
                if (!Selection.Buildings.Contains(Piece))
                {
                    return false;
                }
            }
            // Dropping a host can also detach notes, chains or trim. Capture their local positions before the native removal.
            Dictionary<FurnitureItem, Vector3> DicFurniture = new Dictionary<FurnitureItem, Vector3>();
            Dictionary<BuildingItem, Vector3> DicBuildings = new Dictionary<BuildingItem, Vector3>();
            if (Next.RemoveFurniture.Count > 0 || Next.RemoveBuilding.Count > 0)
            {
                foreach (FurnitureItem Piece in Selection.Furniture)
                {
                    DicFurniture.Add(Piece, Piece.Position);
                }
                foreach (BuildingItem Piece in Selection.Buildings)
                {
                    DicBuildings.Add(Piece, Piece.Position);
                }
            }
            Next.Apply(Selection, FirstPlacement);
            FirstPlacement = false;
            RemovedStructure = Selection.Structure != null && !Selection.Structure.Alive;
            BuildResult Inverse = new BuildResult();
            Inverse.Valid = true;
            Inverse.RemoveFurniture.AddRange(Next.AddFurniture);
            Inverse.RemoveBuilding.AddRange(Next.AddBuilding);
            foreach (KeyValuePair<FurnitureItem, Vector3> Entry in DicFurniture)
            {
                if (!Selection.Furniture.Contains(Entry.Key))
                {
                    Entry.Key.Position = Entry.Value;
                    Inverse.AddFurniture.Add(Entry.Key);
                    if (EditingPlayer != null)
                    {
                        Vector3 Local = Selection.ToChunk(Entry.Value);
                        LifeKnowledge.ShareRemovedFurniture(Selection.Lot, Chunk, Entry.Key, Local, EditingPlayer, EditingPlayer.Controlled);
                    }
                }
            }
            foreach (KeyValuePair<BuildingItem, Vector3> Entry in DicBuildings)
            {
                if (!Selection.Buildings.Contains(Entry.Key))
                {
                    Entry.Key.Position = Entry.Value;
                    Inverse.AddBuilding.Add(Entry.Key);
                }
            }
            if (EditingPlayer != null)
            {
                foreach (FurnitureItem Restored in Next.AddFurniture)
                {
                    LifeKnowledge.SharePlacedFurniture(Selection.Lot, Chunk, Restored, EditingPlayer);
                }
            }
            Next = Inverse;
            return true;
        }
    }
}
