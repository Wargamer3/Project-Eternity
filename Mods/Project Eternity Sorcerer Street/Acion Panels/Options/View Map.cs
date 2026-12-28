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
        private const float CursorPixelsPerSecond = 480;
        private const float PanUnitsPerSecond = 124;
        private const float PanUnitsPerSecondAtCursorLimit = 207;
        private const float MouseEdgePanPerUpdate = 3.45f;
        private const float CursorLimitLeft = 190;
        private const float CursorLimitRight = 1220;
        private const float CursorLimitTop = 30;
        private const float CursorLimitBottom = 620;

        protected Vector3 CursorPosition;
        protected Vector3 CameraTarget;
        private Camera3D PreviousCamera;
        protected Camera3D Camera;
        protected TerrainSorcererStreet ActiveTerrain;
        private bool CursorFollowsMouse;
        private Vector2 CameraTargetMinimum;
        private Vector2 CameraTargetMaximum;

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
            SetCameraTargetLimits();

            Player ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            Vector3 PlayerPosition = new Vector3(ActivePlayer.GamePiece.X, ActivePlayer.GamePiece.Z, ActivePlayer.GamePiece.Y);
            CursorPosition = GetSelectionViewport().Project(PlayerPosition, Camera.Projection, Camera.View, Matrix.Identity);
            UpdateActiveTerrain();
        }

        /// <summary>
        /// The camera keeps its height while it moves, so a land much higher than its target is in the middle of the screen only once the target is behind it.
        /// </summary>
        private void SetCameraTargetLimits()
        {
            Vector3 ViewDirection = Camera.LookAtTarget - Camera.CameraPosition3D;
            Vector2 HalfTile = new Vector2(Map.TileSize.X, Map.TileSize.Y) / 2f;
            CameraTargetMinimum = Vector2.Zero;
            CameraTargetMaximum = new Vector2(Map.MapSize.X * Map.TileSize.X, Map.MapSize.Y * Map.TileSize.Y);

            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet Territory in ActiveLayer.ArrayTerrain)
                {
                    if (Territory.TerrainTypeIndex == 0)
                    {
                        continue;
                    }

                    float HeightShare = (Territory.WorldPosition.Z - CameraTarget.Y) / ViewDirection.Y;
                    Vector2 TerritoryCenter = new Vector2(Territory.WorldPosition.X, Territory.WorldPosition.Y) + HalfTile;
                    Vector2 CenteringTarget = TerritoryCenter - new Vector2(ViewDirection.X, ViewDirection.Z) * HeightShare;
                    CameraTargetMinimum = Vector2.Min(CameraTargetMinimum, CenteringTarget);
                    CameraTargetMaximum = Vector2.Max(CameraTargetMaximum, CenteringTarget);
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Camera == null)
            {
                return;
            }

            Vector2 HeldDirection = GetHeldDirection();
            if (HeldDirection != Vector2.Zero)
            {
                CursorFollowsMouse = false;
                MoveCursor(gameTime, HeldDirection);
            }
            else if (MouseHelper.MouseMoved())
            {
                CursorFollowsMouse = true;
                CursorPosition.X = MathHelper.Clamp(MouseHelper.MouseStateCurrent.X, 0, Constants.Width);
                CursorPosition.Y = MathHelper.Clamp(MouseHelper.MouseStateCurrent.Y, 0, Constants.Height);
            }

            if (CursorFollowsMouse)
            {
                PanAtScreenEdges();
            }

            UpdateActiveTerrain();
        }

        private Vector2 GetHeldDirection()
        {
            Vector2 HeldDirection = Vector2.Zero;
            if (ActiveInputManager.InputLeftHold())
            {
                HeldDirection.X -= 1;
            }
            if (ActiveInputManager.InputRightHold())
            {
                HeldDirection.X += 1;
            }
            if (ActiveInputManager.InputUpHold())
            {
                HeldDirection.Y -= 1;
            }
            if (ActiveInputManager.InputDownHold())
            {
                HeldDirection.Y += 1;
            }

            return HeldDirection;
        }

        private void MoveCursor(GameTime gameTime, Vector2 Direction)
        {
            float Ratio = Constants.Height / 720f;
            float ElapsedSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            float NextX = CursorPosition.X + Direction.X * CursorPixelsPerSecond * Ratio * ElapsedSeconds;
            float NextY = CursorPosition.Y + Direction.Y * CursorPixelsPerSecond * Ratio * ElapsedSeconds;
            CursorPosition.X = MathHelper.Clamp(NextX, CursorLimitLeft * Ratio, CursorLimitRight * Ratio);
            CursorPosition.Y = MathHelper.Clamp(NextY, CursorLimitTop * Ratio, CursorLimitBottom * Ratio);

            float PanSpeed = PanUnitsPerSecond;
            if (CursorPosition.X != NextX || CursorPosition.Y != NextY)
            {
                PanSpeed = PanUnitsPerSecondAtCursorLimit;
            }

            // A straight direction crosses the board tiles in diagonal and pans on both board axes, a diagonal one follows a single axis.
            PanCamera(Direction * PanSpeed * ElapsedSeconds / Direction.LengthSquared());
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
            CursorPosition = GetTerrainScreenPosition(Terrain);
            ActiveTerrain = Terrain;
        }

        private Vector3 GetTerrainScreenPosition(TerrainSorcererStreet Terrain)
        {
            Vector3 Center = new Vector3(Terrain.WorldPosition.X + Map.TileSize.X / 2f, Terrain.WorldPosition.Z, Terrain.WorldPosition.Y + Map.TileSize.Y / 2f);
            return GetSelectionViewport().Project(Center, Camera.Projection, Camera.View, Matrix.Identity);
        }

        protected bool MoveCursorToTerrain(GameTime gameTime, TerrainSorcererStreet Terrain)
        {
            Vector3 Difference = GetTerrainScreenPosition(Terrain) - CursorPosition;
            float CursorStep = CursorPixelsPerSecond * Constants.Height / 720f * (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector2 Direction = Vector2.Zero;
            if (Math.Abs(Difference.X) > CursorStep)
            {
                Direction.X = Math.Sign(Difference.X);
            }
            if (Math.Abs(Difference.Y) > CursorStep)
            {
                Direction.Y = Math.Sign(Difference.Y);
            }
            if (Direction == Vector2.Zero)
            {
                PlaceCursorOnTerrain(Terrain);
                return true;
            }

            MoveCursor(gameTime, Direction);
            ActiveTerrain = null;

            // The camera moves toward the terrain as well, so the cursor can pass over it within one update.
            Vector3 ScreenPosition = GetTerrainScreenPosition(Terrain);
            if ((ScreenPosition.X - CursorPosition.X) * Difference.X < 0)
            {
                CursorPosition.X = ScreenPosition.X;
            }
            if ((ScreenPosition.Y - CursorPosition.Y) * Difference.Y < 0)
            {
                CursorPosition.Y = ScreenPosition.Y;
            }
            return false;
        }

        private void PanAtScreenEdges()
        {
            int BorderWidth = Constants.Width / 10;
            int BorderHeight = Constants.Height / 10;
            Vector2 Pan = Vector2.Zero;
            if (CursorPosition.X < BorderWidth)
            {
                Pan.X = -MathHelper.Clamp((BorderWidth - CursorPosition.X) / BorderWidth, 0, 1) * MouseEdgePanPerUpdate;
            }
            else if (CursorPosition.X > Constants.Width - BorderWidth)
            {
                Pan.X = MathHelper.Clamp((CursorPosition.X - Constants.Width + BorderWidth) / BorderWidth, 0, 1) * MouseEdgePanPerUpdate;
            }
            if (CursorPosition.Y < BorderHeight)
            {
                Pan.Y = -MathHelper.Clamp((BorderHeight - CursorPosition.Y) / BorderHeight, 0, 1) * MouseEdgePanPerUpdate;
            }
            else if (CursorPosition.Y > Constants.Height - BorderHeight)
            {
                Pan.Y = MathHelper.Clamp((CursorPosition.Y - Constants.Height + BorderHeight) / BorderHeight, 0, 1) * MouseEdgePanPerUpdate;
            }
            if (Pan != Vector2.Zero)
            {
                PanCamera(Pan);
            }
        }

        private void PanCamera(Vector2 Pan)
        {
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
            CameraTarget.X = MathHelper.Clamp(CameraTarget.X, CameraTargetMinimum.X, CameraTargetMaximum.X);
            CameraTarget.Z = MathHelper.Clamp(CameraTarget.Z, CameraTargetMinimum.Y, CameraTargetMaximum.Y);
            SetTarget();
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
            float Ratio = Constants.Height / 720f;
            MenuHelper.DrawFingerIcon(g, new Vector2(CursorPosition.X - 84 * Ratio, CursorPosition.Y - 18 * Ratio), Ratio);

            if (ActiveTerrain != null)
            {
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
