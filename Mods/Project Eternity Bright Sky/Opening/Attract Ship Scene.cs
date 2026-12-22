using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's last scene, the ship's field (InitProcI and DrawProcI): a piece of the map only its first shot shows, a rock that stands at
    /// a place of its own in the second, and a shadow under Toan alone, from a higher light.
    /// </summary>
    public class AttractShipScene : AttractScene
    {
        public const int RockActor = 2;

        private const int FieldCamera = 18;
        private const int RockCamera = 19;
        private const int FieldPlace = 4;
        private const float ShadowLightHeight = 1.3f;

        /// <summary>
        /// The ticks of the second shot the rock changes its motion at, and the frame it takes each up from.
        /// </summary>
        private const int RockBreakTick = 330;
        private const float RockFirstFrame = 2f;
        private const float RockTurn = 1.92f;
        private static readonly Vector3 RockPlace = new Vector3(260.26f, 507.76f, 520.5f);

        private int RockTicks;

        public AttractShipScene(OpeningStage Stage, AttractSetup Setup)
            : base(Stage, Setup)
        {
            RockTicks = 0;
        }

        public override void StepMotion()
        {
            base.StepMotion();
            Setup.ListPlace[FieldPlace].IsShown = Stage.Script.CameraNumber == FieldCamera;
            StepRock();
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            Stage.Lighting = Config.Lighting;
            Stage.ApplyFog(Config, Config.FogFar);
            DrawPlaces();
            Stage.ApplyFog(null, 0f);
            for (int A = RockActor - 1; A <= RockActor; ++A)
            {
                if (IsActorShown(A))
                {
                    Stage.DrawActor(ArrayActor[A]);
                }
            }

            if (IsActorShown(0))
            {
                Vector3 ShadowLight = Config.Lighting.ArrayLightDirection[0];
                ShadowLight.Y = ShadowLightHeight;
                DrawShadows(ShadowLight);
                Stage.DrawActor(ArrayActor[0]);
            }

            DrawBlur();
        }

        protected override bool IsActorShadowed(int ActorIndex)
        {
            return ActorIndex == 0;
        }

        private void StepRock()
        {
            if (Stage.Script.CameraNumber != RockCamera)
            {
                RockTicks = 0;
                return;
            }

            OpeningActor Rock = ArrayActor[RockActor];
            if (Rock != null)
            {
                if (RockTicks == 0)
                {
                    PlaceRock(Rock);
                    Rock.Character.SetMotion(0, false, false);
                    Rock.Character.SetFrame(RockFirstFrame);
                }
                else if (RockTicks == RockBreakTick)
                {
                    PlaceRock(Rock);
                    Rock.Character.SetMotion(1, false, true);
                    Rock.Character.SetFrame(RockFirstFrame);
                }
                else if (RockTicks == RockBreakTick + 1)
                {
                    Rock.Character.SetMotion(1, false, false);
                }
            }

            ++RockTicks;
        }

        private static void PlaceRock(OpeningActor Rock)
        {
            Rock.Character.Position = RockPlace;
            Rock.Character.Rotation = new Vector3(0f, RockTurn, 0f);
        }
    }
}
