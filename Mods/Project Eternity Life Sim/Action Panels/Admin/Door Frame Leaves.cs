using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The door leaves hung in the selected door frames that the selection itself leaves out, so moving or turning a frame carries
    // its leaves along and they keep belonging to it.
    static class DoorFrameLeaves
    {
        public static Dictionary<FurnitureItem, MapInfo> GetUnselectedLeaves(SceneGroup Group)
        {
            Dictionary<FurnitureItem, MapInfo> DicChunkByLeaf = new Dictionary<FurnitureItem, MapInfo>();
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
            {
                IList<BuildingItem> ListBuildings = Entry.Value.LooseBuildings;
                IList<FurnitureItem> ListFurniture = Entry.Value.LooseFurniture;
                if (Entry.Key.Structure != null)
                {
                    ListBuildings = Entry.Key.Structure.Buildings;
                    ListFurniture = Entry.Key.Structure.Furniture;
                }
                foreach (BuildingItem Frame in ListBuildings)
                {
                    if (Frame != Entry.Key || Frame.Kind != BuildingKind.Door)
                    {
                        continue;
                    }
                    foreach (FurnitureItem Leaf in ListFurniture)
                    {
                        if (!Group.DicSelected.ContainsKey(Leaf) && !DicChunkByLeaf.ContainsKey(Leaf) && BuiltDoor.BelongsToFrame(Leaf, Frame))
                        {
                            DicChunkByLeaf.Add(Leaf, Entry.Value);
                        }
                    }
                }
            }
            return DicChunkByLeaf;
        }
    }
}
