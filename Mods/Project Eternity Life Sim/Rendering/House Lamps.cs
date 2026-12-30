using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The lamps that light one house, whose shadow maps are drawn once and kept while the house stands near the camera.
    /// </summary>
    public sealed class HouseLamps
    {
        // The light that goes with them, which names the lamps and where their bulbs are.
        public readonly StructureLightBake Bake;
        // The place of each lamp's shadow map.
        public readonly List<int> ListTile;
        // The game shows the furniture of a house once all its models are loaded. The maps made before that have none either.
        public readonly bool HasFurniture;
        // What stops the light. Null once every map is drawn.
        public StructureTraceScene Scene;
        // How many of the maps are drawn.
        public int DrawnCount;
        // The maps being drawn to take the place of these, once the house or one of its doors changed, or its furniture came. Null most of the time.
        public HouseLamps Next;
        private readonly List<FurnitureItem> ListDoor;
        // Where each door stood when the maps were made, and the last time it was looked at.
        private readonly List<BoxVolume> ListDrawnDoor;
        private readonly List<BoxVolume> ListSeenDoor;

        public HouseLamps(Structure House, StructureLightBake Bake, StructureTraceScene Scene, bool HasFurniture)
        {
            this.Bake = Bake;
            this.Scene = Scene;
            this.HasFurniture = HasFurniture;
            ListTile = new List<int>();
            ListDoor = new List<FurnitureItem>();
            ListDrawnDoor = new List<BoxVolume>();
            ListSeenDoor = new List<BoxVolume>();
            foreach (FurnitureItem ActiveFurniture in House.Furniture)
            {
                if (ActiveFurniture.Kind == BoxKind.DoorLeaf)
                {
                    ListDoor.Add(ActiveFurniture);
                    ListDrawnDoor.Add(ActiveFurniture.VisibleBody());
                    ListSeenDoor.Add(ActiveFurniture.VisibleBody());
                }
            }
        }

        public bool IsReady()
        {
            return DrawnCount == ListTile.Count;
        }

        // A door moved since the maps were made, and has stopped.
        public bool HasMovedDoor()
        {
            bool HasMoved = false;
            bool HasStopped = true;
            for (int D = 0; D < ListDoor.Count; D++)
            {
                BoxVolume Body = ListDoor[D].VisibleBody();
                HasMoved = HasMoved || !IsSamePlace(Body, ListDrawnDoor[D]);
                HasStopped = HasStopped && IsSamePlace(Body, ListSeenDoor[D]);
                ListSeenDoor[D] = Body;
            }

            return HasMoved && HasStopped;
        }

        private static bool IsSamePlace(BoxVolume First, BoxVolume Second)
        {
            return First.Position == Second.Position && First.Angle == Second.Angle;
        }
    }
}
