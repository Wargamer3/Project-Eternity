using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's Brownboo (InitProcC and DrawProcC): the village and its pond, whose water follows what the camera looks at.
    /// </summary>
    public class AttractVillageScene : AttractScene
    {
        private const int WaterSize = 32;
        private const float WaterReach = 120f;
        private const float WaterShake = -0.5f;
        private static readonly Vector4 WaterParameters = new Vector4(0.1f, 0.015f, 0f, 2f);

        private readonly DungeonWaterSurface Water;

        public AttractVillageScene(OpeningStage Stage, AttractSetup Setup)
            : base(Stage, Setup)
        {
            Water = new DungeonWaterSurface(Stage.Device, new DungeonWaterSurfaceInfo("attract village", WaterSize, WaterSize,
                new Vector3(-WaterReach, 0f, -WaterReach), new Vector3(WaterReach, 0f, WaterReach), Vector3.Zero, WaterParameters, new Vector3(FullAlpha),
                new bool[] { false, false, false }, DungeonWaterSurfaceInfo.NoPart));
            Water.IsDrawn = true;
            Water.HasOwner = true;
            Water.IsOwnerShown = true;
        }

        public override void StepPicture()
        {
            Water.Shake(Stage.Randomizer.Next(WaterSize), Stage.Randomizer.Next(WaterSize), WaterShake);
            Water.Hamon();
            base.StepPicture();
        }

        protected override void DrawGround()
        {
            Vector3 WaterPlace = Stage.Camera.LookAt;
            WaterPlace.Y = 0f;
            Water.OwnerWorld = Matrix.CreateTranslation(WaterPlace);
            Water.Draw(Stage.Device, Stage.View, Stage.Projection, Stage.Camera.Eye, Stage.Camera.LookAt - Stage.Camera.Eye, Stage.Frame.GetSceneCopy(Stage.Device));
            Stage.PrepareDevice();
        }
    }
}
