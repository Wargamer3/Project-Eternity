using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds a placed piece in the furniture or building list that holds it: its building's lists, or its chunk's loose pieces.
    static class PlacedPieceLists
    {
        // The piece as furniture, or null when it is a building piece.
        public static FurnitureItem GetFurniture(PlacedPiece Piece, MapInfo Chunk)
        {
            IList<FurnitureItem> ListFurniture = Chunk.LooseFurniture;
            if (Piece.Structure != null)
            {
                ListFurniture = Piece.Structure.Furniture;
            }
            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                if (Furnishing == Piece)
                {
                    return Furnishing;
                }
            }
            return null;
        }

        // The piece as a building piece, or null when it is furniture.
        public static BuildingItem GetBuilding(PlacedPiece Piece, MapInfo Chunk)
        {
            IList<BuildingItem> ListBuildings = Chunk.LooseBuildings;
            if (Piece.Structure != null)
            {
                ListBuildings = Piece.Structure.Buildings;
            }
            foreach (BuildingItem Part in ListBuildings)
            {
                if (Part == Piece)
                {
                    return Part;
                }
            }
            return null;
        }
    }
}
