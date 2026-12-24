using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the nine holes of the title's extras (CSphida::Omake_SetUp and the programs of the dungeons' dXX_sfida scripts): a made floor of a dungeon, always the
    /// same, with its distortion, its ball and the shots given.
    /// </summary>
    public class SphedaHole
    {
        public readonly int DungeonNumber;

        /// <summary>
        /// A floor of the dungeon with the pieces, the light and the sounds of the hole.
        /// </summary>
        public readonly int FloorNumber;
        public readonly string MapName;
        public readonly string LayoutName;
        public readonly int Program;
        public readonly Vector3 PinPosition;
        public readonly Vector3 BallPosition;
        public readonly int ShotCount;

        public SphedaHole(int DungeonNumber, int FloorNumber, string MapName, string LayoutName, int Program, Vector3 PinPosition, Vector3 BallPosition, int ShotCount)
        {
            this.DungeonNumber = DungeonNumber;
            this.FloorNumber = FloorNumber;
            this.MapName = MapName;
            this.LayoutName = LayoutName;
            this.Program = Program;
            this.PinPosition = PinPosition;
            this.BallPosition = BallPosition;
            this.ShotCount = ShotCount;
        }
    }
}
