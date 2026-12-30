using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wall of the first bell towers, which older worlds still have.
    public static class BellTowerLayout
    {
        public const string StoneWall = "Content/Life Sim/Assets/Models/Bell Tower/Bell Tower Wall.glb";

        public static SurfaceItem Surface()
        {
            return new SurfaceItem { ModelSize = new Vector3(0.103679f, 5.999404f, 2.000073f) - new Vector3(-0.138232f, 0.001451f, -0.000052f) };
        }
    }
}
