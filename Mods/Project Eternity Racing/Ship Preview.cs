using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Shows a craft's model as the race builds it, with its metallic paint, its decal and its engine flames or thrusters at full thrust,
    /// on a stage of sky, ground grid and shadow, inside the edges of its hull box. The vehicle editor and the garage show crafts with it.
    /// A decal path without a built texture shows no decal. A vehicle with model parts shows them in its body color instead of its shapes,
    /// with the metallic paint and the decal on the front; the parts stay loaded, so that choosing another part shows it at once.
    /// The camera turns around the hull's center. The craft selection draws the ship alone in its own scene and in its tiles' pictures.
    /// </summary>
    public class ShipPreview
    {
        /// <summary>
        /// The flames at full thrust, as the race draws them once the thrust settles: the shapes' flame cones half the hull's length,
        /// the thrusters stretched by the original's length per thrust.
        /// </summary>
        private const float FlameShare = 0.5f;
        private const float FlameOpacity = 0.8f;
        private const float StartDistanceShare = 1.6f;
        private const float NearPlaneShare = 0.01f;
        private const float FarPlaneShare = 20f;

        private readonly GraphicsDevice PreviewGraphicsDevice;
        private readonly ContentManager Content;
        private readonly SolidShapeDrawer PartDrawer;
        private readonly DecalShapeDrawer DecalDrawer;
        private readonly MetallicPaintDrawer PaintDrawer;
        private readonly Effect PartPaintShader;
        private readonly TranslucentShapeDrawer TranslucentDrawer;
        private readonly ShapeMesh FlameShape;
        private readonly ShipPreviewStage Stage;
        private readonly RacingSceneTarget SceneTarget;
        private readonly ShipModelParts PreviewParts;
        private ShipPartPaintEffect PartPaintEffect;
        private ShipModel PreviewModel;
        private PhysicsConstants PreviewPhysics;
        private Color PaintColor;
        private Vector3 ThrusterGlow;
        private Color FlameColor;
        private Texture2D DecalTexture;
        private ShipPaint PreviewPaint;

        public ShipPreview(GraphicsDevice PreviewGraphicsDevice, ContentManager Content)
        {
            this.PreviewGraphicsDevice = PreviewGraphicsDevice;
            this.Content = Content;

            PartDrawer = new SolidShapeDrawer(PreviewGraphicsDevice);
            DecalDrawer = new DecalShapeDrawer(PreviewGraphicsDevice);
            PaintDrawer = new MetallicPaintDrawer(PreviewGraphicsDevice, Content.Load<Effect>("Shaders/Racing Metallic Paint"));
            PartPaintShader = Content.Load<Effect>("Shaders/Racing Ship Part Paint");
            TranslucentDrawer = new TranslucentShapeDrawer(PreviewGraphicsDevice);
            FlameShape = ShapeMesh.CreateUnitCone();
            Stage = new ShipPreviewStage(PreviewGraphicsDevice);
            SceneTarget = new RacingSceneTarget(PreviewGraphicsDevice, Content.Load<Effect>("Shaders/Racing Scene Display"), RacingScreenMaterials.Load(PreviewGraphicsDevice, Content));
            PreviewParts = new ShipModelParts(PreviewGraphicsDevice, Content);
        }

        /// <summary>
        /// Frees the scene target's render targets and the model parts' buffers, textures and environment cube.
        /// </summary>
        public void Dispose()
        {
            SceneTarget.Dispose();
            PreviewParts.Unload();
        }

        public bool HasCraft()
        {
            return PreviewModel != null;
        }

        /// <summary>
        /// The camera's distance from the hull's center that shows the whole ship.
        /// </summary>
        public float GetStartCameraDistance()
        {
            return StartDistanceShare * PreviewPhysics.HullLength;
        }

        /// <summary>
        /// Lights the ship's parts by the light of the scene it is shown in.
        /// </summary>
        public void SetLight(ModelLight SceneLight)
        {
            PreviewParts.SetLight(SceneLight);
        }

        /// <summary>
        /// The ship's paint reflects the cube of the map it is shown in; null keeps the paint's own.
        /// </summary>
        public void SetLevelEnvironment(TextureCube MapEnvironment)
        {
            PreviewParts.SetLevelEnvironment(MapEnvironment);
        }

        /// <summary>
        /// Shows no ship until the next craft.
        /// </summary>
        public void HideCraft()
        {
            PreviewModel = null;
        }

        /// <summary>
        /// Rebuilds the model from the vehicle's hull and model layout and the craft's parts, paint and engine.
        /// </summary>
        public void ShowCraft(RacingVehicle Vehicle, RacingCraft Craft)
        {
            PhysicsConstants Physics = Vehicle.Physics;
            ShipPaint Paint = Craft.Paint;
            PreviewPaint = Paint;
            PreviewModel = new ShipModel(Physics, Vehicle.Model, Paint);
            PreviewPhysics = Physics;
            PreviewParts.ShowParts(Vehicle.Model.PartFolder, Craft.GetListModelPart(Vehicle));
            PaintColor = Paint.GetBaseColor();
            DecalTexture = null;
            if (Paint.HasDecal() && File.Exists("Content/" + Paint.DecalPath + ".xnb"))
            {
                DecalTexture = Content.Load<Texture2D>(Paint.DecalPath);
            }

            Texture2D CustomTexture = null;
            if (Paint.HasCustomTexture() && File.Exists("Content/" + Paint.CustomTexturePath + ".xnb"))
            {
                CustomTexture = Content.Load<Texture2D>(Paint.CustomTexturePath);
            }

            PartPaintEffect = new ShipPartPaintEffect(PartPaintShader, Paint, DecalTexture, CustomTexture);

            ThrusterGlow = Vehicle.GetEngine(Craft.EngineName).GetThrusterGlow();
            FlameColor = new Color(ThrusterGlow);
            Stage.ShowHull(Physics);
        }

        /// <summary>
        /// Draws the scene into the race's linear scene target, in the hull's frame: X along the nose, Y to the left and Z up,
        /// in simulation units from the hull's center, so that the ship looks as it does in the race.
        /// </summary>
        public void DrawToTarget(int Width, int Height, Color BackColor, float CameraYaw, float CameraPitch, float CameraDistance)
        {
            SceneTarget.Begin(Width, Height, BackColor);
            DrawScene(CameraYaw, CameraPitch, CameraDistance);
            SceneTarget.End(null);
        }

        /// <summary>
        /// Draws the last scene drawn to the target on the whole viewport.
        /// </summary>
        public void DrawOnViewport()
        {
            SceneTarget.DrawOnViewport(null);
        }

        /// <summary>
        /// Draws the ship alone over the back color, seen from the camera turned around the hull's center, into the picture, which keeps it.
        /// </summary>
        public void DrawPicture(RenderTarget2D Picture, Color BackColor, float CameraYaw, float CameraPitch, float CameraDistance)
        {
            SceneTarget.Begin(Picture.Width, Picture.Height, BackColor);
            Matrix View = GetHullCameraView(CameraYaw, CameraPitch, CameraDistance);
            DrawShip(View, GetHullCameraProjection(), Matrix.Identity);
            SceneTarget.End(null);

            PreviewGraphicsDevice.SetRenderTarget(Picture);
            PreviewGraphicsDevice.Clear(BackColor);
            SceneTarget.DrawOnViewport(null);
            PreviewGraphicsDevice.SetRenderTarget(null);
        }

        /// <summary>
        /// Draws the ship at its hull's placement in the world, as the race draws it, with its engine flames or thrusters at full thrust.
        /// </summary>
        public void DrawShip(Matrix View, Matrix Projection, Matrix HullToWorld)
        {
            if (PreviewParts.HasParts())
            {
                PreviewParts.Draw(View, Projection, HullToWorld, PreviewPhysics, PaintColor, 1f, PartPaintEffect, null, ThrusterGlow, 0f);
                PreviewParts.DrawThrusters(View, Projection, HullToWorld, PreviewPhysics, ThrusterGlow, Vehicule3D.ThrusterLengthPerThrust, 0f);
                return;
            }

            DrawShapes(View, Projection, HullToWorld);

            TranslucentDrawer.Begin(View, Projection);
            foreach (Vector3 Nozzle in PreviewModel.ListNozzle)
            {
                TranslucentDrawer.Draw(FlameShape, PreviewModel.GetFlamePlacement(Nozzle, FlameShare) * HullToWorld, FlameColor, FlameOpacity);
            }

            TranslucentDrawer.End();
        }

        /// <summary>
        /// Draws the ship's depth at its hull's placement into the scene depth the drawer has bound, so that the scenery's blended part stays behind it.
        /// </summary>
        public void DrawSceneDepth(ShipSceneDepthDrawer DepthDrawer, Matrix HullToWorld)
        {
            if (PreviewParts.HasParts())
            {
                PreviewParts.DrawSceneDepth(DepthDrawer, HullToWorld, PreviewPhysics);
                return;
            }

            foreach (ShipModelPart ActivePart in PreviewModel.ListPart)
            {
                DepthDrawer.DrawShape(ActivePart.Shape, ActivePart.HullPlacement * HullToWorld);
            }
        }

        private Matrix GetHullCameraView(float CameraYaw, float CameraPitch, float CameraDistance)
        {
            Vector3 CameraDirection = new Vector3((float)(Math.Cos(CameraPitch) * Math.Cos(CameraYaw)), (float)(Math.Cos(CameraPitch) * Math.Sin(CameraYaw)), (float)Math.Sin(CameraPitch));
            return Matrix.CreateLookAt(CameraDirection * CameraDistance, Vector3.Zero, Vector3.UnitZ);
        }

        private Matrix GetHullCameraProjection()
        {
            float HullLength = PreviewModel.HullLength;
            return Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, PreviewGraphicsDevice.Viewport.AspectRatio, NearPlaneShare * HullLength, FarPlaneShare * HullLength);
        }

        private void DrawScene(float CameraYaw, float CameraPitch, float CameraDistance)
        {
            Stage.DrawSky();

            Matrix View = GetHullCameraView(CameraYaw, CameraPitch, CameraDistance);
            Matrix Projection = GetHullCameraProjection();

            Stage.DrawGround(View, Projection);
            DrawShip(View, Projection, Matrix.Identity);
            Stage.DrawHullEdges(View, Projection);
        }

        private void DrawShapes(Matrix View, Matrix Projection, Matrix HullToWorld)
        {
            PartDrawer.Begin(View, Projection);
            foreach (ShipModelPart ActivePart in PreviewModel.ListPart)
            {
                if (!HasMetallicPaint(ActivePart.Paint))
                {
                    PartDrawer.Draw(ActivePart.Shape, ActivePart.HullPlacement * HullToWorld, ShipPaintColors.GetPartColor(ActivePart.Paint, PaintColor));
                }
            }

            PartDrawer.End();

            if (PreviewPaint.IsMetallic)
            {
                PaintDrawer.Begin(View, Projection, PreviewPaint);
                foreach (ShipModelPart ActivePart in PreviewModel.ListPart)
                {
                    if (HasMetallicPaint(ActivePart.Paint))
                    {
                        PaintDrawer.Draw(ActivePart.Shape, ActivePart.HullPlacement * HullToWorld, ShipPaintColors.GetPartColor(ActivePart.Paint, PaintColor));
                    }
                }

                PaintDrawer.End();
            }

            if (DecalTexture != null)
            {
                DecalDrawer.Begin(View, Projection, DecalTexture);
                foreach (ShipModelPart ActiveDecalPart in PreviewModel.ListDecalPart)
                {
                    DecalDrawer.Draw(ActiveDecalPart.Shape, ActiveDecalPart.HullPlacement * HullToWorld, 1f);
                }

                DecalDrawer.End();
            }
        }

        /// <summary>
        /// The canopy is glass, as in the race.
        /// </summary>
        private bool HasMetallicPaint(ShipModelPart.Paints PartPaint)
        {
            return PreviewPaint.IsMetallic && PartPaint != ShipModelPart.Paints.Canopy;
        }
    }
}
