using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The podium's 3D world, the original's Podium map: its scenery, the series' first three pilots' crafts on PlayerStart_1, 2 and 3, each turned
    /// by its start's yaw and bobbing down and back up in its SetVehicle matinee, and the looping camera of PlayCameraSequence, InterpData_0: its
    /// director cuts between four cameras, each moving along its keys with its field of view, and fades the screen from and to black between them.
    /// The world takes Unreal's coordinates as the race does, the scenery from its glTF axes. Each ship is lit by the level's lights at its place,
    /// as the craft selection lights its ship at the origin.
    /// </summary>
    public class RacingPodiumStage
    {
        private const string SceneryShaderPath = "Shaders/Scenery Material";
        private const string SceneDisplayShaderPath = "Shaders/Racing Scene Display";
        private const float CameraSequenceLength = 31.00012f;
        private const float HoverLength = 3.48407f;
        private const float CameraAspectRatio = 16f / 9f;
        private const float UnrealRotationToRadians = MathHelper.TwoPi / 65536f;

        /// <summary>
        /// PlayerStart_1, 2 and 3, the first, second and third places, at the height a ship settles to over its step. The original drops its ships
        /// from the starts onto the steps, whose tops are 304.7, 180.9 and 94.9 under them, and lets their hover hold them; here a ship rests as high
        /// over its step as the craft selection's ship over Customization's floor at the end of its drop, 134.75.
        /// </summary>
        private static readonly Vector3[] ArrayPodiumLocation = new Vector3[] { new Vector3(-1069.1151f, -304.2551f, 439.45f), new Vector3(-2098.459f, -623.0737f, 315.65f), new Vector3(-84.87f, -599.3499f, 229.65f) };
        private static readonly int[] ArrayPodiumYaw = new int[] { 11286, 22529, 11832 };

        private readonly GraphicsDevice StageGraphicsDevice;
        private readonly SceneryModel Scenery;
        private readonly SceneryDrawer SceneryRenderer;
        private readonly RacingSceneTarget SceneTarget;
        private readonly ShipSceneDepthDrawer ShipDepthDrawer;
        private readonly List<ShipPreview> ListPodiumShip;
        private readonly List<PhysicsConstants> ListPodiumPhysics;
        private readonly List<RacingMenuCurve> ListHoverCurve;
        private readonly List<RacingPodiumShot> ListShot;
        private readonly RacingMenuCurve FadeCurve;
        private readonly Matrix SceneryToWorld;
        private readonly Matrix SimulationToWorld;
        /// <summary>
        /// The map's cube the ships' paint reflects, null when the map gives none.
        /// </summary>
        private readonly TextureCube LevelEnvironment;
        private float StageTime;
        private Matrix View;
        private Matrix Projection;

        public RacingPodiumStage(GraphicsDevice StageGraphicsDevice, ContentManager Content, string SceneryFilePath)
        {
            this.StageGraphicsDevice = StageGraphicsDevice;

            Scenery = new SceneryModel(StageGraphicsDevice, SceneryFilePath);
            SceneryRenderer = new SceneryDrawer(StageGraphicsDevice, Content.Load<Effect>(SceneryShaderPath));
            SceneTarget = new RacingSceneTarget(StageGraphicsDevice, Content.Load<Effect>(SceneDisplayShaderPath), RacingScreenMaterials.Load(StageGraphicsDevice, Content));
            ShipDepthDrawer = new ShipSceneDepthDrawer(StageGraphicsDevice, Content.Load<Effect>(ShipSceneDepthDrawer.DepthShaderPath));
            ListPodiumShip = new List<ShipPreview>();
            ListPodiumPhysics = new List<PhysicsConstants>();
            SimulationToWorld = GetSimulationToWorld();
            Matrix GltfToSimulation = new Matrix(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);
            SceneryToWorld = GltfToSimulation * SimulationToWorld;
            LevelEnvironment = RacingEnvironmentCube.LoadSceneryCube(StageGraphicsDevice, Content, SceneryFilePath);

            ListHoverCurve = new List<RacingMenuCurve>();
            ListHoverCurve.Add(new RacingMenuCurve().AddKey(0f, 0f).AddKey(1.70685f, -11.0001f).AddKey(3.46702f, -0.0001f));
            ListHoverCurve.Add(new RacingMenuCurve().AddKey(0f, 0f).AddKey(1.76017f, -8.0001f).AddKey(3.4678f, -0.0001f));
            ListHoverCurve.Add(new RacingMenuCurve().AddKey(0f, 0f).AddKey(1.73f, -10.0002f).AddKey(3.48243f, -0.0002f));

            ListShot = new List<RacingPodiumShot>();
            ListShot.Add(new RacingPodiumShot(0f, new RacingMenuCurve().AddKey(0f, 35f))
                .AddKey(-0.03876f, new Vector3(-350.1826f, 307.6974f, 301.3935f), -9.0527f, -76.355f)
                .AddKey(3.08807f, new Vector3(-87.0783f, 354.7724f, 306.4164f), -6.0425f, -91.5381f));
            ListShot.Add(new RacingPodiumShot(2.88134f, new RacingMenuCurve().AddKey(0f, 35f))
                .AddKey(2.62748f, new Vector3(-2214.1296f, 329.9431f, 187.2705f), -4.9219f, -87.0117f)
                .AddKey(6.50453f, new Vector3(-1833.61f, 290.9502f, 428.2705f), -9.3164f, -106.875f));
            ListShot.Add(new RacingPodiumShot(6.14653f, new RacingMenuCurve().AddKey(9.91107f, 50f).AddKey(18.47733f, 56f))
                .AddUserKey(5.70354f, new Vector3(-1607.0431f, 229.7541f, 616.2708f), 31.9922f, -56.0742f, Vector3.Zero, 0f, 0f)
                .AddUserKey(7.77286f, new Vector3(-1039.4635f, 429.9597f, 430.051f), 0.9668f, -91.9116f, new Vector3(258.0227f, -52.8627f, -58.0041f), -1.7641f, -18.2498f)
                .AddKey(11.89587f, new Vector3(-541.7624f, 193.9049f, 409.2967f), -0.6342f, -136.7358f));
            ListShot.Add(new RacingPodiumShot(11.52738f, new RacingMenuCurve().AddKey(0f, 20f))
                .AddUserKey(11.85506f, new Vector3(-1477.2444f, 5328.1025f, 65.9999f), 7.9102f, -87.0247f, Vector3.Zero, 0f, 0f)
                .AddUserKey(24.88834f, new Vector3(-1497.2284f, 4739.2598f, 1404.8427f), -4.9219f, -86.8359f, new Vector3(-4.4904f, 0.2908f, 148.0268f), 0.2964f, 0.0134f)
                .AddKey(31.69011f, new Vector3(-1477.2766f, 4426.1738f, 1630.9994f), 4.5703f, -86.9988f));

            FadeCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(1.51174f, 0f).AddKey(2.88134f, 1f).AddKey(4.01837f, 0f).AddKey(4.90875f, 0f).AddKey(6.13738f, 1f)
                .AddKey(7.96796f, 0f).AddKey(10.20542f, 0f).AddKey(11.53515f, 1f).AddKey(12.86489f, 0f);
            StageTime = 0f;
        }

        public void Dispose()
        {
            Scenery.Dispose();
            SceneTarget.Dispose();
            foreach (ShipPreview PodiumShip in ListPodiumShip)
            {
                PodiumShip.Dispose();
            }

            if (LevelEnvironment != null)
            {
                LevelEnvironment.Dispose();
            }
        }

        /// <summary>
        /// Puts the next place's craft on its step, the first place first.
        /// </summary>
        public void AddPodiumCraft(ContentManager Content, RacingVehicle PodiumVehicle, RacingCraft PodiumCraft)
        {
            ShipPreview NewShip = new ShipPreview(StageGraphicsDevice, Content);
            NewShip.ShowCraft(PodiumVehicle, PodiumCraft);
            NewShip.SetLight(GetShipLight(ArrayPodiumLocation[ListPodiumShip.Count]));
            NewShip.SetLevelEnvironment(LevelEnvironment);
            ListPodiumShip.Add(NewShip);
            ListPodiumPhysics.Add(PodiumVehicle.Physics);
        }

        public void Update(float DeltaTime)
        {
            StageTime += DeltaTime;
            SceneryRenderer.AdvanceTime(DeltaTime);
            Scenery.TickParticles(DeltaTime);
        }

        /// <summary>
        /// The director's fade: how black the screen is over the scene.
        /// </summary>
        public float GetFadeAlpha()
        {
            return FadeCurve.GetValue(StageTime % CameraSequenceLength);
        }

        /// <summary>
        /// Draws the scenery's opaque part, the ships and their depth, then the scenery's blended part, into the scene target of the given size.
        /// </summary>
        public void DrawScene(int Width, int Height)
        {
            SceneTarget.Begin(Width, Height, Color.Black);
            UpdateCamera();

            SceneryRenderer.DrawOpaque(Scenery, View, Projection, SceneryToWorld, SceneTarget.LinearTarget, SceneTarget.SceneDepthTarget);
            for (int S = 0; S < ListPodiumShip.Count; ++S)
            {
                ListPodiumShip[S].DrawShip(View, Projection, GetHullToWorld(S));
            }

            ShipDepthDrawer.Begin(SceneTarget.SceneDepthTarget, View, Projection, 1f / SceneryToWorld.Right.Length());
            for (int S = 0; S < ListPodiumShip.Count; ++S)
            {
                ListPodiumShip[S].DrawSceneDepth(ShipDepthDrawer, GetHullToWorld(S));
            }

            ShipDepthDrawer.End(SceneTarget.LinearTarget);

            SceneryRenderer.DrawBlended(Scenery, View, Projection, SceneryToWorld, SceneTarget.LinearTarget, SceneTarget.SceneDepthTarget, SceneTarget.SceneColorTarget);
            SceneTarget.End(GetPostProcess());
        }

        public void DrawOnViewport()
        {
            SceneTarget.DrawOnViewport(GetPostProcess());
        }

        private SceneryPostProcess GetPostProcess()
        {
            if (Scenery.PostProcess == null)
            {
                return null;
            }

            return RacePostProcess.GetFramePostProcess(Scenery.PostProcess, 0f, false, 0f);
        }

        /// <summary>
        /// The camera the director has cut to looks along its pitch and yaw from its place, in Unreal's axes, Z up. Its horizontal field of view
        /// spans the camera's 16:9 frame, so the height's field stays on any screen.
        /// </summary>
        private void UpdateCamera()
        {
            float SequenceTime = StageTime % CameraSequenceLength;
            RacingPodiumShot ActiveShot = ListShot[0];
            foreach (RacingPodiumShot CutShot in ListShot)
            {
                if (CutShot.CutTime <= SequenceTime)
                {
                    ActiveShot = CutShot;
                }
            }

            float CameraPitch = ActiveShot.GetPitch(SequenceTime);
            float CameraYaw = ActiveShot.GetYaw(SequenceTime);
            Vector3 LookDirection = new Vector3(MathF.Cos(CameraPitch) * MathF.Cos(CameraYaw), MathF.Cos(CameraPitch) * MathF.Sin(CameraYaw), MathF.Sin(CameraPitch));
            Vector3 WorldCameraLocation = Vector3.Transform(ActiveShot.GetLocation(SequenceTime), SimulationToWorld);
            Vector3 WorldLookDirection = Vector3.TransformNormal(LookDirection, SimulationToWorld);
            Vector3 WorldUp = Vector3.TransformNormal(Vector3.UnitZ, SimulationToWorld);
            WorldLookDirection.Normalize();
            WorldUp.Normalize();
            View = Matrix.CreateLookAt(WorldCameraLocation, WorldCameraLocation + WorldLookDirection, WorldUp);

            float VerticalFieldOfView = 2f * MathF.Atan(MathF.Tan(ActiveShot.GetFieldOfView(SequenceTime) / 2f) / CameraAspectRatio);
            Projection = Matrix.CreatePerspectiveFieldOfView(VerticalFieldOfView, StageGraphicsDevice.Viewport.AspectRatio, Camera3D.DefaultNearPlane, Camera3D.DefaultFarPlane);
        }

        /// <summary>
        /// The hull's place in the world: the body on its step, moved by its bob and turned by the step's yaw.
        /// </summary>
        private Matrix GetHullToWorld(int PlaceIndex)
        {
            PhysicsConstants PodiumPhysics = ListPodiumPhysics[PlaceIndex];
            float HoverHeight = ListHoverCurve[PlaceIndex].GetValue(StageTime % HoverLength);
            Vector3 ShipLocation = ArrayPodiumLocation[PlaceIndex] + new Vector3(0f, 0f, HoverHeight);
            Matrix HullToBody = Matrix.CreateTranslation(PodiumPhysics.HullForwardOffset, 0f, PodiumPhysics.HullUpOffset);
            return HullToBody * Matrix.CreateRotationZ(ArrayPodiumYaw[PlaceIndex] * UnrealRotationToRadians) * Matrix.CreateTranslation(ShipLocation) * SimulationToWorld;
        }

        /// <summary>
        /// The level's lights on a ship at the given place in Unreal's coordinates, which the scenery holds as (X, Z, Y).
        /// </summary>
        private ModelLight GetShipLight(Vector3 ShipLocation)
        {
            return RacingShipLighting.GetShipLight(Scenery.Lighting, SceneryToWorld, new Vector3(ShipLocation.X, ShipLocation.Z, ShipLocation.Y));
        }

        /// <summary>
        /// Takes Unreal's coordinates and units to the world's, as the race's ships and scenery.
        /// </summary>
        private static Matrix GetSimulationToWorld()
        {
            Matrix SimulationToWorldAxes = Matrix.Identity;
            SimulationToWorldAxes.Right = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitX));
            SimulationToWorldAxes.Up = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitY));
            SimulationToWorldAxes.Backward = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitZ));
            return SimulationToWorldAxes * Matrix.CreateScale(1f / ShipSimulationSpace.UnitsPerWorldUnit);
        }

        private static Vector3 ToXna(System.Numerics.Vector3 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }
    }
}
