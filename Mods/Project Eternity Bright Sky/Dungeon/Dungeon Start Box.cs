using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A small box an interlude floor's start places (program 100's _SET_IBOX), holding the event script's item of that game number, such
    /// as the gate key the Divine Beast Cave places on floor 8.
    /// </summary>
    public class DungeonStartBox
    {
        public readonly Vector3 Position;
        public readonly int ItemNumber;

        public DungeonStartBox(Vector3 Position, int ItemNumber)
        {
            this.Position = Position;
            this.ItemNumber = ItemNumber;
        }
    }
}
