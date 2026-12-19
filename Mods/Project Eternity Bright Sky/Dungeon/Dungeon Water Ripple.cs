using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A ring spreading on the water (WaterWaveLing): it starts 2 wide around where the character meets the surface, grows 0.2 a tick and fades
    /// over its 45 ticks of life.
    /// </summary>
    public class DungeonWaterRipple
    {
        public Vector3 Center;
        public float Radius;
        public int Life;

        public DungeonWaterRipple()
        {
            Center = Vector3.Zero;
            Radius = 0f;
            Life = 0;
        }
    }
}
