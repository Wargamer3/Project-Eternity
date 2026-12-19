using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a random floor or its back floor keeps while the tram has the player on the other one (MainDungeonMap and UraDungeonMap, with
    /// DngEventMan and UraEventMan, MainRandomItem and SubRandomItem): its map, its boxes, its trap circles and Atla, its mini map and the
    /// items lying on it. Its monsters do not wait: each ride lays them out again (ArrangementPos).
    /// </summary>
    public class DungeonFloorState
    {
        public readonly DungeonFloor Floor;
        public readonly DungeonTreasureBoxes Boxes;
        public readonly List<DungeonTrapCircle> ListTrapCircle;
        public readonly DungeonAtlaBalls AtlaBalls;
        public readonly DungeonMiniMap MiniMap;
        public readonly List<DungeonDrop> ListDrop;

        /// <summary>
        /// The floor's state; the two lists are copied.
        /// </summary>
        public DungeonFloorState(DungeonFloor Floor, DungeonTreasureBoxes Boxes, List<DungeonTrapCircle> ListTrapCircle, DungeonAtlaBalls AtlaBalls,
            DungeonMiniMap MiniMap, List<DungeonDrop> ListDrop)
        {
            this.Floor = Floor;
            this.Boxes = Boxes;
            this.ListTrapCircle = new List<DungeonTrapCircle>(ListTrapCircle);
            this.AtlaBalls = AtlaBalls;
            this.MiniMap = MiniMap;
            this.ListDrop = new List<DungeonDrop>(ListDrop);
        }
    }
}
