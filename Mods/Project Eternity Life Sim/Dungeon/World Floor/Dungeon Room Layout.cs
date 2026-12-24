using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pieces of one room and its halls, placed in the floor's units.
    public sealed class DungeonRoomLayout
    {
        public readonly string Name;
        public readonly List<BuildingItem> ListBuilding;
        public readonly List<FurnitureItem> ListFurniture;

        public DungeonRoomLayout(string Name)
        {
            this.Name = Name;
            ListBuilding = new List<BuildingItem>();
            ListFurniture = new List<FurnitureItem>();
        }

        // Moves every piece, to place the room around another origin.
        public void Shift(Vector3 Offset)
        {
            foreach (BuildingItem RoomBuilding in ListBuilding)
            {
                RoomBuilding.Position += Offset;
            }

            foreach (FurnitureItem RoomFurniture in ListFurniture)
            {
                RoomFurniture.Position += Offset;
            }
        }
    }
}
