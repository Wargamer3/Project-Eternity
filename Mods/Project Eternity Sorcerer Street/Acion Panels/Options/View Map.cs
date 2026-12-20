using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelViewMap : ActionPanelSorcererStreet
    {
        protected Vector3 CursorPosition;
        protected Vector3 CameraTarget;
        private Camera3D PreviousCamera;
        protected Camera3D Camera;
        protected TerrainSorcererStreet ActiveTerrain;

        public ActionPanelViewMap(SorcererStreetMap Map)
            : base("View Map", Map, true)
        {
        }

        protected ActionPanelViewMap(string Name, SorcererStreetMap Map, bool CanCancel)
            : base(Name, Map, CanCancel)
        {
        }

        public override void OnSelect()
        {
            if (GameScreen.GraphicsDevice == null || Map.Camera3D == null)
            {
                return;
            }

            if (Camera != null)
            {
                Map.Camera3DOverride = Camera;
                return;
            }

            PreviousCamera = Map.Camera3DOverride;
            Camera3D SourceCamera = Map.Camera3D;
            if (PreviousCamera != null)
            {
                SourceCamera = PreviousCamera;
            }
            Camera = new DefaultCamera(GameScreen.GraphicsDevice);
            Camera.View = SourceCamera.View;
            Camera.Projection = SourceCamera.Projection;
            Camera.CameraPosition3D = SourceCamera.CameraPosition3D;
            Camera.CameraRotation = SourceCamera.CameraRotation;
            Camera.LookAtTarget = SourceCamera.LookAtTarget;
            CameraTarget = SourceCamera.LookAtTarget;
            Map.Camera3DOverride = Camera;

            Player ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            Vector3 PlayerPosition = new Vector3(ActivePlayer.GamePiece.X, ActivePlayer.GamePiece.Z, ActivePlayer.GamePiece.Y);
            CursorPosition = GetSelectionViewport().Project(PlayerPosition, Camera.Projection, Camera.View, Matrix.Identity);
            UpdateActiveTerrain();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Camera == null)
            {
                return;
            }
            if (MouseHelper.MouseMoved())
            {
                CursorPosition.X = MathHelper.Clamp(CursorPosition.X + MouseHelper.MouseStateCurrent.X - MouseHelper.MouseStateLast.X, 0, Constants.Width);
                CursorPosition.Y = MathHelper.Clamp(CursorPosition.Y + MouseHelper.MouseStateCurrent.Y - MouseHelper.MouseStateLast.Y, 0, Constants.Height);
            }
            UpdateCamera();
            SetTarget();
            UpdateActiveTerrain();
        }

        private Viewport GetSelectionViewport()
        {
            return new Viewport(0, 0, Constants.Width, Constants.Height);
        }

        private void UpdateActiveTerrain()
        {
            Viewport SelectionViewport = GetSelectionViewport();
            Vector3 NearPoint = SelectionViewport.Unproject(new Vector3(CursorPosition.X, CursorPosition.Y, 0), Camera.Projection, Camera.View, Matrix.Identity);
            Vector3 FarPoint = SelectionViewport.Unproject(new Vector3(CursorPosition.X, CursorPosition.Y, 1), Camera.Projection, Camera.View, Matrix.Identity);
            Ray SelectionRay = new Ray(NearPoint, Vector3.Normalize(FarPoint - NearPoint));
            float ClosestDistance = Vector3.Distance(NearPoint, FarPoint);
            ActiveTerrain = null;
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet Territory in ActiveLayer.ArrayTerrain)
                {
                    if (Territory.TerrainTypeIndex == 0)
                    {
                        continue;
                    }
                    Plane Surface = new Plane(Vector3.Up, -Territory.WorldPosition.Z);
                    Nullable<float> Distance = SelectionRay.Intersects(Surface);
                    if (!Distance.HasValue || Distance.Value >= ClosestDistance)
                    {
                        continue;
                    }
                    Vector3 Intersection = SelectionRay.Position + SelectionRay.Direction * Distance.Value;
                    if (Intersection.X >= Territory.WorldPosition.X && Intersection.X <= Territory.WorldPosition.X + Map.TileSize.X
                        && Intersection.Z >= Territory.WorldPosition.Y && Intersection.Z <= Territory.WorldPosition.Y + Map.TileSize.Y)
                    {
                        ClosestDistance = Distance.Value;
                        ActiveTerrain = Territory;
                    }
                }
            }
        }

        protected void PlaceCursorOnTerrain(TerrainSorcererStreet Terrain)
        {
            Vector3 Center = new Vector3(Terrain.WorldPosition.X + Map.TileSize.X / 2f, Terrain.WorldPosition.Z, Terrain.WorldPosition.Y + Map.TileSize.Y / 2f);
            CursorPosition = GetSelectionViewport().Project(Center, Camera.Projection, Camera.View, Matrix.Identity);
            ActiveTerrain = Terrain;
        }

        protected bool MoveCursorToTerrain(GameTime gameTime, TerrainSorcererStreet Terrain)
        {
            Vector3 Center = new Vector3(Terrain.WorldPosition.X + Map.TileSize.X / 2f, Terrain.WorldPosition.Z, Terrain.WorldPosition.Y + Map.TileSize.Y / 2f);
            Vector3 ScreenCenter = GetSelectionViewport().Project(Center, Camera.Projection, Camera.View, Matrix.Identity);
            Vector2 Difference = new Vector2(ScreenCenter.X - CursorPosition.X, ScreenCenter.Y - CursorPosition.Y);
            float CursorStep = Convert.ToSingle(0.3 * gameTime.ElapsedGameTime.TotalMilliseconds);
            if (Difference.LengthSquared() > CursorStep * CursorStep)
            {
                Difference.Normalize();
                CursorPosition.X = MathHelper.Clamp(CursorPosition.X + Difference.X * CursorStep, 0, Constants.Width);
                CursorPosition.Y = MathHelper.Clamp(CursorPosition.Y + Difference.Y * CursorStep, 0, Constants.Height);
                ActiveTerrain = null;
                return false;
            }
            CursorPosition = ScreenCenter;
            ActiveTerrain = Terrain;
            return true;
        }

        public void UpdateCamera()
        {
            float MaxCursorSpeed = 5;
            int BorderWidth = Constants.Width / 10;
            int BorderHeight = Constants.Height / 10;
            Vector2 Pan = Vector2.Zero;
            if (CursorPosition.X < BorderWidth)
            {
                Pan.X = -MathHelper.Clamp((BorderWidth - CursorPosition.X) / BorderWidth, 0, 1) * MaxCursorSpeed;
            }
            else if (CursorPosition.X > Constants.Width - BorderWidth)
            {
                Pan.X = MathHelper.Clamp((CursorPosition.X - Constants.Width + BorderWidth) / BorderWidth, 0, 1) * MaxCursorSpeed;
            }
            if (CursorPosition.Y < BorderHeight)
            {
                Pan.Y = -MathHelper.Clamp((BorderHeight - CursorPosition.Y) / BorderHeight, 0, 1) * MaxCursorSpeed;
            }
            else if (CursorPosition.Y > Constants.Height - BorderHeight)
            {
                Pan.Y = MathHelper.Clamp((CursorPosition.Y - Constants.Height + BorderHeight) / BorderHeight, 0, 1) * MaxCursorSpeed;
            }
            if (Pan == Vector2.Zero)
            {
                return;
            }
            Matrix CameraWorld = Matrix.Invert(Camera.View);
            Vector3 PanRight = new Vector3(CameraWorld.Right.X, 0, CameraWorld.Right.Z);
            Vector3 PanDown = new Vector3(-CameraWorld.Up.X, 0, -CameraWorld.Up.Z);
            if (PanRight.LengthSquared() == 0)
            {
                PanRight = Vector3.Cross(PanDown, Vector3.Up);
            }
            if (PanDown.LengthSquared() == 0)
            {
                PanDown = new Vector3(CameraWorld.Backward.X, 0, CameraWorld.Backward.Z);
            }
            PanRight.Normalize();
            PanDown.Normalize();
            CameraTarget += PanRight * Pan.X + PanDown * Pan.Y;
            CameraTarget.X = MathHelper.Clamp(CameraTarget.X, 0, Map.MapSize.X * Map.TileSize.X);
            CameraTarget.Z = MathHelper.Clamp(CameraTarget.Z, 0, Map.MapSize.Y * Map.TileSize.Y);
        }

        public void SetTarget()
        {
            Vector3 Translation = CameraTarget - Camera.LookAtTarget;
            if (Translation == Vector3.Zero)
            {
                return;
            }
            Camera.CameraPosition3D += Translation;
            Camera.LookAtTarget = CameraTarget;
            Camera.View = Matrix.CreateTranslation(-Translation) * Camera.View;
        }

        public void RestoreCamera()
        {
            if (Map.Camera3DOverride == Camera)
            {
                Map.Camera3DOverride = PreviousCamera;
            }
            Camera = null;
            PreviousCamera = null;
        }

        protected override void OnCancelPanel()
        {
            RestoreCamera();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelViewMap(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawFingerIcon(g, new Vector2(CursorPosition.X - 84, CursorPosition.Y  - 18));

            if (ActiveTerrain != null)
            {
                float Ratio = Constants.Height / 720f;
                float LandInformationX = 96 * Ratio;
                float CreatureInformationX = 698 * Ratio;
                if (CursorPosition.X >= Constants.Width / 2f)
                {
                    LandInformationX = 714 * Ratio;
                    CreatureInformationX = 112 * Ratio;
                }

                ActionPanelPlayerDefault.DrawLandInformation(g, Map, ActiveTerrain, LandInformationX, 469 * Ratio);
                if (ActiveTerrain.DefendingCreature != null)
                {
                    ActionPanelPlayerDefault.DrawCreatureInformation(g, Map, ActiveTerrain, CreatureInformationX, 52 * Ratio);
                }
            }
        }

        public override string ToString()
        {
            return "Look over the entire map.";
        }
    }
}
