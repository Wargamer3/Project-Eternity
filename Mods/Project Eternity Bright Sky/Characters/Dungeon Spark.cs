using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A spark where one of Osmond's bullets met the map, a slot of the game's CHIT_MACHINGUN_EFFECT: it starts at its step's ticks, loses one
    /// each tick the shots move, the tick it was set included, and shows while its ticks left are 0 or more, one cell of basefx00 after the
    /// other.
    /// </summary>
    public class DungeonSpark
    {
        public const int Off = -1;

        public Vector3 Position;
        public int TicksLeft;

        /// <summary>
        /// The shot step whose pellet left the spark, which says how it looks and how long it lasts.
        /// </summary>
        public PlayerShotStep Look;

        public bool IsShown
        {
            get
            {
                return TicksLeft >= 0 && Look != null;
            }
        }

        public DungeonSpark()
        {
            Position = Vector3.Zero;
            TicksLeft = Off;
            Look = null;
        }

        /// <summary>
        /// The cell of the spark's row it shows: 2 - timer / 6 for Osmond's bullets, so the first cell for five ticks, then six each.
        /// </summary>
        public int GetCell()
        {
            if (Look.MapSparkCellTicks <= 0)
            {
                return 0;
            }

            return Look.MapSparkTicks / Look.MapSparkCellTicks - TicksLeft / Look.MapSparkCellTicks;
        }
    }
}
