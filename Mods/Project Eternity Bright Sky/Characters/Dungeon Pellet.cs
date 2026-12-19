using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One plain shot of a character in flight (a slot of the game's CSHOT for Xiao's stones, CSHOT_MACHINGUN for Osmond's bullets): it flies
    /// straight without gravity until it meets a monster or the map, or its life runs out. Cell is its picture in its sheet, -1 when unseen.
    /// </summary>
    public class DungeonPellet
    {
        public bool IsActive;
        public Vector3 Position;
        public Vector3 Velocity;
        public int TicksLeft;
        public int Damage;
        public int Character;
        public int HitId;
        public bool Flinches;
        public float HitRadius;
        public int HitTicks;
        public bool HitsOnMap;
        public int Cell;

        /// <summary>
        /// The step that fired the pellet when it leaves a spark where it meets the map, or null.
        /// </summary>
        public PlayerShotStep SparkStep;

        public DungeonPellet()
        {
            IsActive = false;
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            TicksLeft = 0;
            Damage = 0;
            Character = 0;
            HitId = 0;
            Flinches = true;
            HitRadius = 0f;
            HitTicks = DungeonShotHit.LifeTicks;
            HitsOnMap = false;
            Cell = -1;
            SparkStep = null;
        }
    }
}
