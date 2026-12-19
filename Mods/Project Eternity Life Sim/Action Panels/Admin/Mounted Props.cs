using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The props fixed to the selected walls, windows, beams and floors that the selection itself leaves out: wall lanterns, beam corners,
    // ceiling fixtures and chains, with whatever those props hold in turn. Moving or turning the support carries them along, so they stay
    // on it with their light and flame instead of hanging where it was.
    static class MountedProps
    {
        public static Dictionary<FurnitureItem, MapInfo> GetUnselectedProps(SceneGroup Group)
        {
            Dictionary<FurnitureItem, MapInfo> DicChunkByProp = new Dictionary<FurnitureItem, MapInfo>();
            // Every piece that moves, so a sign is carried only when both chains it hangs from move with it.
            Dictionary<PlacedPiece, MapInfo> DicMoving = new Dictionary<PlacedPiece, MapInfo>(Group.DicSelected);
            List<FurnitureItem> ListCarriedProps = new List<FurnitureItem>();
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
            {
                if (!SceneGroup.SupportsProps(Entry.Key))
                {
                    continue;
                }

                List<BuildingItem> ListBuildings = GetBuildings(Entry.Key, Entry.Value);
                foreach (BuildingItem Support in ListBuildings)
                {
                    if (Support == Entry.Key)
                    {
                        CarryHeldProps(null, Support, GetFurniture(Entry.Key, Entry.Value), ListBuildings, Entry.Value, DicMoving, DicChunkByProp, ListCarriedProps);
                        break;
                    }
                }
            }

            // A carried shelf, chain or fitting brings what it holds, down to the lantern at the end of a chain.
            for (int P = 0; P < ListCarriedProps.Count; P++)
            {
                FurnitureItem CarriedProp = ListCarriedProps[P];
                if (SceneGroup.SupportsProps(CarriedProp))
                {
                    MapInfo Chunk = DicChunkByProp[CarriedProp];
                    CarryHeldProps(CarriedProp, null, GetFurniture(CarriedProp, Chunk), GetBuildings(CarriedProp, Chunk), Chunk, DicMoving, DicChunkByProp, ListCarriedProps);
                }
            }

            return DicChunkByProp;
        }

        // Adds the props the support holds that do not move yet. Door leaves follow their frame through DoorFrameLeaves instead.
        static void CarryHeldProps(FurnitureItem SurfaceSupport, BuildingItem BuildingSupport, List<FurnitureItem> ListFurniture, List<BuildingItem> ListBuildings, MapInfo Chunk,
            Dictionary<PlacedPiece, MapInfo> DicMoving, Dictionary<FurnitureItem, MapInfo> DicChunkByProp, List<FurnitureItem> ListCarriedProps)
        {
            float Tile = MapCursor.TileOf(null);
            if (Chunk.MapMapContainer != null)
            {
                Tile = MapCursor.TileOf(Chunk.MapMapContainer.ActiveMap);
            }

            foreach (FurnitureItem HeldProp in ListFurniture)
            {
                if (HeldProp.Kind == BoxKind.DoorLeaf || DicMoving.ContainsKey(HeldProp))
                {
                    continue;
                }
                if (!SceneGroup.SupportsAttachment(SurfaceSupport, BuildingSupport, HeldProp, ListFurniture, ListBuildings, Tile, DicMoving))
                {
                    continue;
                }

                DicMoving.Add(HeldProp, Chunk);
                DicChunkByProp.Add(HeldProp, Chunk);
                ListCarriedProps.Add(HeldProp);
            }
        }

        static List<FurnitureItem> GetFurniture(PlacedPiece Support, MapInfo Chunk)
        {
            if (Support.Structure != null)
            {
                return Support.Structure.Furniture;
            }

            return Chunk.LooseFurniture;
        }

        static List<BuildingItem> GetBuildings(PlacedPiece Support, MapInfo Chunk)
        {
            if (Support.Structure != null)
            {
                return Support.Structure.Buildings;
            }

            return Chunk.LooseBuildings;
        }
    }
}
