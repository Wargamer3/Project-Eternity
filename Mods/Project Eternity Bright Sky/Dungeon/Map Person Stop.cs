using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A place someone of a map walks to (MOVE_TO), and how long they stay there (WAIT).
    /// </summary>
    public class MapPersonStop
    {
        public readonly Vector3 Position;
        public int WaitTicks;

        public MapPersonStop(Vector3 Position)
        {
            this.Position = Position;
            WaitTicks = 0;
        }
    }
}
