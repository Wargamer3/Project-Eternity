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
    /// The craft selection's 3D world, as the original shows its vehicles in the menu's level: the scenery, the chosen ship at the level's origin
    /// turned by its matinee's yaw of -90 degrees, and the camera's view of the ship's class or of one of its parts. A new ship drops from its matinee's height to its hover
    /// height in ShipSelected's matinee, then bobs in the looping one; both move it from its place along Unreal's axes. The camera's place and turn
    /// move toward the view's, each by three times the frame's time of what is left, as VInterpTo and RInterpTo. The field of view is the original's
    /// FIPlayerCamera.DefaultFOV of 56.25 degrees across a 4:3 screen, which FIGameViewportClient.FindNewFOV widens for a wider one,
    /// 2 * atan(tan(DefaultFOV / 2) * AspectRatioRatio): the height's field stays. The world takes Unreal's coordinates as the race does, the scenery
    /// from its glTF axes. The ship is lit by the level's lights, as Unreal lights a movable object: in Customization, the directional light and the
    /// two point lights above the ship that light only static and dynamic objects.
    /// </summary>
    public class RacingShipSelectStage
    {
        private const string SceneryShaderPath = "Shaders/Scenery Material";
        private const string SceneDisplayShaderPath = "Shaders/Racing Scene Display";
        private const float ShipYaw = -MathHelper.PiOver2;
        private const float CameraInterpolationSpeed = 3f;
        private const float DefaultFieldOfView = 56.25f * MathHelper.Pi / 180f;
        private const float DefaultAspectRatio = 4f / 3f;
        private const float UnrealRotationToRadians = MathHelper.TwoPi / 65536f;

        private readonly GraphicsDevice StageGraphicsDevice;
        private readonly SceneryModel Scenery;
        private readonly SceneryDrawer SceneryRenderer;
        private readonly RacingSceneTarget SceneTarget;
        private readonly ShipSceneDepthDrawer ShipDepthDrawer;
        private readonly ShipPreview ShownShip;
        private readonly Matrix SceneryToWorld;
        private readonly Matrix SimulationToWorld;
        /// <summary>
        /// The map's cube the ship's paint reflects, null when the map gives none.
        /// </summary>
        private readonly TextureCube LevelEnvironment;
        private readonly RacingMenuCurve DropSideCurve;
        private readonly RacingMenuCurve DropHeightCurve;
        private readonly RacingMenuCurve BobHeightCurve;
        private PhysicsConstants ShownPhysics;
        private Vector3 CameraLocation;
        private Vector3 TargetCameraLocation;
        private float CameraPitch;
        private float CameraYaw;
        private float TargetCameraPitch;
        private float TargetCameraYaw;
        private float ShipTime;
        private Matrix View;
        private Matrix Projection;

        public RacingShipSelectStage(GraphicsDevice StageGraphicsDevice, ContentManager Content, string SceneryFilePath)
        {
            this.StageGraphicsDevice = StageGraphicsDevice;

            Scenery = new SceneryModel(StageGraphicsDevice, SceneryFilePath);
            SceneryRenderer = new SceneryDrawer(StageGraphicsDevice, Content.Load<Effect>(SceneryShaderPath));
            SceneTarget = new RacingSceneTarget(StageGraphicsDevice, Content.Load<Effect>(SceneDisplayShaderPath), RacingScreenMaterials.Load(StageGraphicsDevice, Content));
            ShipDepthDrawer = new ShipSceneDepthDrawer(StageGraphicsDevice, Content.Load<Effect>(ShipSceneDepthDrawer.DepthShaderPath));
            ShownShip = new ShipPreview(StageGraphicsDevice, Content);
            SimulationToWorld = GetSimulationToWorld();
            Matrix GltfToSimulation = new Matrix(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);
            SceneryToWorld = GltfToSimulation * SimulationToWorld;

            DropSideCurve = new RacingMenuCurve().AddKey(0.023f, -2.98f).AddKey(0.675f, 0f).AddKey(1.733f, 0f).AddKey(2.965f, 0f);
            DropHeightCurve = new RacingMenuCurve().AddKey(0.023f, 0f).AddKey(0.675f, -22.38f).AddKey(1.733f, -29.75f).AddKey(2.965f, -24.75f);
            BobHeightCurve = new RacingMenuCurve().AddKey(0f, -24.75f).AddKey(1.496f, -29.75f).AddKey(2.975f, -24.75f);
            ShipTime = 0f;
            ShownShip.SetLight(RacingShipLighting.GetShipLight(Scenery.Lighting, SceneryToWorld, Vector3.Zero));
            LevelEnvironment = RacingEnvironmentCube.LoadSceneryCube(StageGraphicsDevice, Content, SceneryFilePath);
            ShownShip.SetLevelEnvironment(LevelEnvironment);
        }

        public void Dispose()
        {
            Scenery.Dispose();
            SceneTarget.Dispose();
            ShownShip.Dispose();
            if (LevelEnvironment != null)
            {
                LevelEnvironment.Dispose();
            }
        }

        /// <summary>
        /// Shows the craft at the origin. A new ship drops in from the start of ShipSelected's matinee; a repainted one stays where it is.
        /// </summary>
        public void ShowCraft(RacingVehicle Vehicle, RacingCraft Craft, bool IsNewShip)
        {
            ShownShip.ShowCraft(Vehicle, Craft);
            ShownPhysics = Vehicle.Physics;
            if (IsNewShip)
            {
                ShipTime = 0f;
            }
        }

        /// <summary>
        /// Shows no ship, as the garage does on its new craft's tile.
        /// </summary>
        public void HideCraft()
        {
            ShownShip.HideCraft();
        }

        /// <summary>
        /// The camera moves toward the view's place and turn, or is put there at once.
        /// </summary>
        public void SetCamera(RacingShipCameraView ShownView, bool IsMovedAtOnce)
        {
            TargetCameraLocation = ShownView.Location;
            TargetCameraPitch = ShownView.Pitch * UnrealRotationToRadians;
            TargetCameraYaw = ShownView.Yaw * UnrealRotationToRadians;
            if (IsMovedAtOnce)
            {
                CameraLocation = TargetCameraLocation;
                CameraPitch = TargetCameraPitch;
                CameraYaw = TargetCameraYaw;
            }
        }

        public void Update(float DeltaTime)
        {
            ShipTime += DeltaTime;
            float CameraStep = Math.Clamp(DeltaTime * CameraInterpolationSpeed, 0f, 1f);
            CameraLocation += (TargetCameraLocation - CameraLocation) * CameraStep;
            CameraPitch += MathHelper.WrapAngle(TargetCameraPitch - CameraPitch) * CameraStep;
            CameraYaw += MathHelper.WrapAngle(TargetCameraYaw - CameraYaw) * CameraStep;
            SceneryRenderer.AdvanceTime(DeltaTime);
            Scenery.TickParticles(DeltaTime);
        }

        /// <summary>
        /// Draws the scenery's opaque part, the ship and its depth, then the scenery's blended part, into the scene target of the given size.
        /// </summary>
        public void DrawScene(int Width, int Height)
        {
            SceneTarget.Begin(Width, Height, Color.Black);
            UpdateCamera();

            SceneryRenderer.DrawOpaque(Scenery, View, Projection, SceneryToWorld, SceneTarget.LinearTarget, SceneTarget.SceneDepthTarget);
            if (ShownShip.HasCraft())
            {
                Matrix HullToWorld = GetHullToWorld();
                ShownShip.DrawShip(View, Projection, HullToWorld);
                ShipDepthDrawer.Begin(SceneTarget.SceneDepthTarget, View, Projection, 1f / SceneryToWorld.Right.Length());
                ShownShip.DrawSceneDepth(ShipDepthDrawer, HullToWorld);
                ShipDepthDrawer.End(SceneTarget.LinearTarget);
            }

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
        /// The camera looks along its pitch and yaw from its place, in Unreal's axes, Z up.
        /// </summary>
        private void UpdateCamera()
        {
            Vector3 LookDirection = new Vector3(MathF.Cos(CameraPitch) * MathF.Cos(CameraYaw), MathF.Cos(CameraPitch) * MathF.Sin(CameraYaw), MathF.Sin(CameraPitch));
            Vector3 WorldCameraLocation = Vector3.Transform(CameraLocation, SimulationToWorld);
            Vector3 WorldLookDirection = Vector3.TransformNormal(LookDirection, SimulationToWorld);
            Vector3 WorldUp = Vector3.TransformNormal(Vector3.UnitZ, SimulationToWorld);
            WorldLookDirection.Normalize();
            WorldUp.Normalize();
            View = Matrix.CreateLookAt(WorldCameraLocation, WorldCameraLocation + WorldLookDirection, WorldUp);

            float AspectRatio = StageGraphicsDevice.Viewport.AspectRatio;
            float VerticalFieldOfView = 2f * MathF.Atan(MathF.Tan(DefaultFieldOfView / 2f) / DefaultAspectRatio);
            Projection = Matrix.CreatePerspectiveFieldOfView(VerticalFieldOfView, AspectRatio, Camera3D.DefaultNearPlane, Camera3D.DefaultFarPlane);
        }

        /// <summary>
        /// The hull's place in the world, the body at the origin moved by the drop or the bob and turned by the ship's yaw.
        /// </summary>
        private Matrix GetHullToWorld()
        {
            Vector3 ShipOffset = new Vector3(0f, DropSideCurve.GetValue(ShipTime), DropHeightCurve.GetValue(ShipTime));
            if (ShipTime > DropHeightCurve.GetEndTime())
            {
                float BobTime = (ShipTime - DropHeightCurve.GetEndTime()) % BobHeightCurve.GetEndTime();
                ShipOffset = new Vector3(0f, 0f, BobHeightCurve.GetValue(BobTime));
            }

            Matrix HullToBody = Matrix.CreateTranslation(ShownPhysics.HullForwardOffset, 0f, ShownPhysics.HullUpOffset);
            return HullToBody * Matrix.CreateRotationZ(ShipYaw) * Matrix.CreateTranslation(ShipOffset) * SimulationToWorld;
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
