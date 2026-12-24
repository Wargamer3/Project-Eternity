using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What hangs on the walls of a dungeon to light it, and the light it gives.
    public sealed class DungeonLamp
    {
        // Its name in the build catalog.
        public readonly string Name;
        public readonly Vector3 Color;
        public readonly float Intensity;
        public readonly float Reach;
        // Two lamps never hang closer than this.
        public readonly float Spacing;
        // A wall shorter than this many cells holds none.
        public readonly int ShortestWallCells;

        public DungeonLamp(string Name, Vector3 Color, float Intensity, float ReachCells, float SpacingCells, int ShortestWallCells)
        {
            this.Name = Name;
            this.Color = Color;
            this.Intensity = Intensity;
            Reach = ReachCells * DungeonKit.CellSize;
            Spacing = SpacingCells * DungeonKit.CellSize;
            this.ShortestWallCells = ShortestWallCells;
        }
    }
}
