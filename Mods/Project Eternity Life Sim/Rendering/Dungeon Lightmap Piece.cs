namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A piece of a dungeon floor's Max lightmaps: its model and its first triangle in the floor's charts.
    // DungeonLightVolume finds it by the piece's pose, and the model tells two pieces with the same pose apart.
    public class DungeonLightmapPiece
    {
        public readonly string ModelPath;
        public readonly int TriangleStart;

        public DungeonLightmapPiece(string ModelPath, int TriangleStart)
        {
            this.ModelPath = ModelPath;
            this.TriangleStart = TriangleStart;
        }
    }
}
