using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's Divine Beast Cave (InitProcB, DrawProcB and AtraLight): Toan runs by the waterfall's pool, fights a skeleton with a slash
    /// that shows at the frames of his blows, and is lit by the Atla he finds.
    /// </summary>
    public class AttractCaveScene : AttractScene
    {
        public const int AtlaActor = 2;
        public const int SlashActor = 7;

        private const int Toan = 0;
        private const int RunCamera = 4;
        private const int FightCamera = 5;
        private const int AtlaCamera = 6;
        private const string SlashFrame = "dcol";
        private const int LastSlashFrame = 119;
        private const int FirstStepFrame = 73;
        private const int SecondStepFrame = 83;

        private const int WaterSize = 24;
        private const int ShakenRow = 12;
        private const int ShakenColumn = 4;
        private const float LeastShake = 0.5f;
        private const float ShakeRange = 4.5f;

        private const string AtlaLightFrame = "light01";
        private const int AtlaLight = 4;
        private const float FirstAtlaFrame = 40f;
        private const float ChestHeight = 12f;
        private const float LeastLightDistance = 10f;
        private const float LightPower = 500f;
        private const float AtlaRateStep = 2f;

        /// <summary>
        /// The frames of the fight's camera the blows start at.
        /// </summary>
        private static readonly int[] ArraySlashFrame = { 12, 17, 52, 111 };
        private static readonly Vector3 AtlaColor = new Vector3(0.8359375f, 0.9765625f, 0.66015625f);
        private static readonly Vector3 WaterCorner = new Vector3(260f, 0f, -400f);
        private static readonly Vector3 WaterFarCorner = new Vector3(380f, 0f, -250f);
        private static readonly Vector4 WaterParameters = new Vector4(0.1f, 0.015f, 0f, 2f);
        private static readonly Vector3 WaterColor = new Vector3(100f, 110f, 120f);
        private static readonly Vector3 WaterPlace = new Vector3(0f, -0.4f, 0f);

        private readonly DungeonWaterSurface Water;
        private readonly DungeonRunDust Dust;
        private readonly DungeonLighting AtlaLighting;
        private bool IsLitByAtla;
        private float AtlaRate;
        private int LastSlash;

        public AttractCaveScene(OpeningStage Stage, AttractSetup Setup)
            : base(Stage, Setup)
        {
            Water = new DungeonWaterSurface(Stage.Device, new DungeonWaterSurfaceInfo("attract cave", WaterSize, WaterSize, WaterCorner, WaterFarCorner, Vector3.Zero,
                WaterParameters, WaterColor, new bool[] { false, false, false }, DungeonWaterSurfaceInfo.NoPart));
            Water.IsDrawn = true;
            Water.HasOwner = true;
            Water.IsOwnerShown = true;
            Water.OwnerWorld = Matrix.CreateTranslation(WaterPlace);
            Dust = new DungeonRunDust();
            AtlaLighting = new DungeonLighting();
            IsLitByAtla = false;
            AtlaRate = 0f;
            LastSlash = 0;
        }

        public override void StepMotion()
        {
            base.StepMotion();
            StepSlash();
        }

        public override void StepPicture()
        {
            Water.Shake(ShakenRow, ShakenColumn, LeastShake + ShakeRange * (float)Stage.Randomizer.NextDouble());
            Water.Hamon();
            StepAtlaLight();
            base.StepPicture();
            if (Stage.Script.CameraNumber == RunCamera)
            {
                int ToanFrame = GetActorFrame(Toan);
                if (ToanFrame == FirstStepFrame || ToanFrame == SecondStepFrame)
                {
                    Dust.Start(ArrayActor[Toan].Character.Position);
                }

                Dust.Update();
            }
        }

        protected override void DrawGround()
        {
            Water.Draw(Stage.Device, Stage.View, Stage.Projection, Stage.Camera.Eye, Stage.Camera.LookAt - Stage.Camera.Eye, Stage.Frame.GetSceneCopy(Stage.Device));
            Stage.PrepareDevice();
        }

        protected override void DrawLitActor(int ActorIndex)
        {
            if (ActorIndex == Toan && IsLitByAtla)
            {
                Stage.Lighting = AtlaLighting;
            }

            base.DrawLitActor(ActorIndex);
            Stage.Lighting = Config.Lighting;
        }

        protected override void DrawEffects()
        {
            if (Stage.Script.CameraNumber != RunCamera)
            {
                return;
            }

            Texture2D DustSheet = Stage.Interface.FootDustSheet;
            if (Dust.IsSecondSheet)
            {
                DustSheet = Stage.Interface.FootDustSecondSheet;
            }

            if (DustSheet == null)
            {
                return;
            }

            for (int P = 0; P < DungeonRunDust.PuffCount; ++P)
            {
                int Life = Dust.ArrayLife[P];
                if (Life != 0)
                {
                    Stage.Billboard.Draw(Stage.Device, Stage.View, Stage.Projection, Dust.ArrayPosition[P], DungeonRunDust.GetWidth(Life),
                        DungeonRunDust.GetHeight(Life), DustSheet, DungeonRunDust.Source, true, DungeonRunDust.GetBrightness(Life));
                }
            }

            Stage.PrepareDevice();
        }

        /// <summary>
        /// The slash hangs from Toan's dcol frame through the fight: it starts again at each blow, the last one with a motion of its own, and holds its
        /// last frame between them.
        /// </summary>
        private void StepSlash()
        {
            OpeningActor Slash = ArrayActor[SlashActor];
            if (Slash == null)
            {
                return;
            }

            if (Stage.Script.CameraNumber == FightCamera)
            {
                Slash.Owner.IsShown = true;
            }

            if (!Slash.Owner.IsShown)
            {
                return;
            }

            HoldActor(SlashActor, Toan, SlashFrame);
            int CameraFrame = (int)Stage.Camera.Frame;
            bool IsBlow = CameraFrame == LastSlashFrame;
            int BlowMotion = 1;
            foreach (int SlashStart in ArraySlashFrame)
            {
                if (CameraFrame == SlashStart)
                {
                    IsBlow = true;
                    BlowMotion = 0;
                }
            }

            if (IsBlow && CameraFrame != LastSlash)
            {
                LastSlash = CameraFrame;
                Slash.Owner.Motion = BlowMotion;
                Slash.Character.SetMotion(BlowMotion, false, true);
            }
            else
            {
                Slash.Character.SetMotion(Slash.Owner.Motion, true, false);
            }
        }

        /// <summary>
        /// The Atla shines on Toan from its light01 frame, brighter each tick. The game puts that frame's own place through the frame's whole matrix, so
        /// it counts twice.
        /// </summary>
        private void StepAtlaLight()
        {
            IsLitByAtla = false;
            OpeningActor Atla = ArrayActor[AtlaActor];
            if (Stage.Script.CameraNumber != AtlaCamera || Atla == null || Atla.Character.ActiveModel == null || ArrayActor[Toan] == null
                || Atla.Character.CurrentFrame < FirstAtlaFrame)
            {
                return;
            }

            CharacterModel AtlaModel = Atla.Character.ActiveModel;
            string LightNode = AtlaModel.FindNodeName(AtlaLightFrame);
            if (LightNode.Length == 0)
            {
                return;
            }

            Atla.Character.Pose();
            Matrix LightModel = AtlaModel.GetNodeMatrix(LightNode);
            Matrix LightLocal = LightModel * Matrix.Invert(AtlaModel.GetNodeMatrix(AtlaModel.GetNodeParent(AtlaModel.GetNodeIndex(LightNode))));
            Vector3 LightPlace = Vector3.Transform(LightLocal.Translation, LightModel * Atla.Character.World);
            Vector3 Direction = LightPlace - ArrayActor[Toan].Character.Position - new Vector3(0f, ChestHeight, 0f);
            float Distance = MathHelper.Max(Direction.Length(), LeastLightDistance);
            AtlaLighting.CopyFrom(Config.Lighting);
            AtlaLighting.SetLight(AtlaLight, Direction, AtlaColor * AtlaRate * LightPower / (Distance * Distance));
            AtlaRate += AtlaRateStep;
            IsLitByAtla = true;
        }
    }
}
