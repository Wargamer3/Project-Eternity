using System;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// Shows the map with its track's links and the markers of its track objects and of the selected link's widths, over the scenery.
    /// A marker dragged since the last frame writes its place into the track, which HasTrackChanged then tells.
    /// </summary>
    public class RacingMapViewerControl : Scene3DViewerControl
    {
        public delegate void OnPlaceChosenDelegate(Vector3 ChosenPlace);

        private const float MinimumCameraSpeed = 10f;
        private const float MaximumCameraSpeed = 5000f;
        /// <summary>
        /// How many times faster the camera moves for each notch of the mouse wheel.
        /// </summary>
        private const float CameraSpeedPerWheelNotch = 1.25f;
        /// <summary>
        /// How far over an object its ground may be, for an object sunk a little into it, in world units.
        /// </summary>
        private const float SunkenDepth = 4f;
        /// <summary>
        /// How far under or over an object the ground is looked for, in world units.
        /// </summary>
        private const float GroundSearchDistance = 5000f;
        /// <summary>
        /// Distance from the camera to a place chosen where the mouse points at no ground, in world units.
        /// </summary>
        private const float PlaceDistanceWithoutGround = 100f;

        public RacingMap ActiveMap;
        public FreeCamera MapCamera;
        public TrackLayoutDrawer LayoutDrawer;
        public RaceTrackLink SelectedTrackLink;
        public readonly List<TrackObjectMarker> ListTrackObjectMarker;
        public readonly List<TrackWidthMarker> ListTrackWidthMarker;
        public bool HasTrackChanged;
        /// <summary>
        /// Whether the next click chooses a place, given to OnPlaceChosen, instead of selecting an object.
        /// </summary>
        public bool IsChoosingPlace;
        public OnPlaceChosenDelegate OnPlaceChosen;
        /// <summary>
        /// Whether an object dragged sideways keeps the height it had over the ground when it was picked up.
        /// </summary>
        public bool IsFollowingGround;
        private bool HasGroundUnderDrag;
        private float DragGroundHeight;

        public RacingMapViewerControl()
        {
            ListTrackObjectMarker = new List<TrackObjectMarker>();
            ListTrackWidthMarker = new List<TrackWidthMarker>();

            DoUpdate = Update;
            DoDraw = Draw;
        }

        /// <summary>
        /// The wheel sets how fast the camera moves.
        /// </summary>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            float WheelNotchCount = e.Delta / (float)SystemInformation.MouseWheelScrollDelta;
            MapCamera.CameraSpeed = MathHelper.Clamp(MapCamera.CameraSpeed * MathF.Pow(CameraSpeedPerWheelNotch, WheelNotchCount), MinimumCameraSpeed, MaximumCameraSpeed);

            base.OnMouseWheel(e);
        }

        public override void UpdateProjection()
        {
            base.UpdateProjection();

            ActiveMap.SetProjection(ActiveCamera.Projection);
            foreach (TrackObjectMarker ActiveObjectMarker in ListTrackObjectMarker)
            {
                ActiveObjectMarker.SetProjection(ActiveCamera.Projection);
            }

            foreach (TrackWidthMarker ActiveWidthMarker in ListTrackWidthMarker)
            {
                ActiveWidthMarker.SetProjection(ActiveCamera.Projection);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (IsChoosingPlace && e.Button == MouseButtons.Left)
            {
                IsChoosingPlace = false;
                Focus();
                ActiveMap.PlaceCollisionBoxes(null);
                OnPlaceChosen(GetPlaceUnderMouse(e.X, e.Y));
                return;
            }

            base.OnMouseDown(e);

            if (SelectedObject != null)
            {
                Vector3 GroundPosition;
                ActiveMap.PlaceCollisionBoxes(SelectedObject);
                HasGroundUnderDrag = HasGroundUnder(SelectedObject.Position, SunkenDepth, out GroundPosition);
                DragGroundHeight = GroundPosition.Y - SelectedObject.Position.Y;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!IsFollowingGround || SelectedObject == null)
            {
                base.OnMouseMove(e);
                return;
            }

            Vector3 StartPosition = SelectedObject.Position;
            base.OnMouseMove(e);
            Vector3 SidewaysMovement = SelectedObject.Position - StartPosition;
            SidewaysMovement.Y = 0f;
            if (HasGroundUnderDrag && SidewaysMovement != Vector3.Zero)
            {
                FollowGround(SidewaysMovement.Length());
            }
        }

        /// <summary>
        /// Gives the dragged object back its height over the ground. The ground may have risen as much as the object moved sideways.
        /// Where there is no ground, the object stays at the height it is at.
        /// </summary>
        private void FollowGround(float SidewaysDistance)
        {
            Vector3 GroundPosition;
            if (HasGroundUnder(SelectedObject.Position, SunkenDepth + SidewaysDistance, out GroundPosition))
            {
                SelectedObject.Position = GroundPosition - Vector3.UnitY * DragGroundHeight;
            }
        }

        /// <summary>
        /// Puts the selected object on the ground under it, or on the ground over it when it is buried.
        /// </summary>
        public void DropSelectedObject()
        {
            if (SelectedObject == null)
            {
                return;
            }

            Vector3 GroundPosition;
            ActiveMap.PlaceCollisionBoxes(SelectedObject);
            if (HasGroundUnder(SelectedObject.Position, SunkenDepth, out GroundPosition)
                || HasGroundUnder(SelectedObject.Position, GroundSearchDistance, out GroundPosition))
            {
                SelectedObject.Position = GroundPosition - Vector3.UnitY * GetGroundHeight(SelectedObject);
            }
        }

        /// <summary>
        /// Whether the map has ground under the place raised by the height, and where. The world's Y axis points down.
        /// </summary>
        private bool HasGroundUnder(Vector3 Place, float RaisedHeight, out Vector3 GroundPosition)
        {
            return ActiveMap.CastGroundRay(Place - Vector3.UnitY * RaisedHeight, Vector3.UnitY, RaisedHeight + GroundSearchDistance, out GroundPosition);
        }

        /// <summary>
        /// How high over the ground the object is placed, in world units: as its type is for a track object, or with its lowest corner on it.
        /// </summary>
        public float GetGroundHeight(Object3D PlacedObject)
        {
            foreach (TrackObjectMarker ActiveObjectMarker in ListTrackObjectMarker)
            {
                if (ActiveObjectMarker == PlacedObject)
                {
                    return TrackObjectMarker.GetGroundHeight(ActiveObjectMarker.TrackObject.ObjectType);
                }
            }

            float HighestCorner;
            float LowestCorner;
            PolygonMesh.ProjectPolygon(Vector3.UnitY, PlacedObject.CollisionBox, out HighestCorner, out LowestCorner);

            return LowestCorner - PlacedObject.Position.Y;
        }

        /// <summary>
        /// Where the mouse points at on the ground, or at a distance from the camera when it points at none.
        /// </summary>
        private Vector3 GetPlaceUnderMouse(int MouseX, int MouseY)
        {
            Vector3 NearPoint = ControlViewport.Unproject(new Vector3(MouseX, MouseY, 0f), ActiveCamera.Projection, ActiveCamera.View, Matrix.Identity);
            Vector3 FarPoint = ControlViewport.Unproject(new Vector3(MouseX, MouseY, 1f), ActiveCamera.Projection, ActiveCamera.View, Matrix.Identity);
            Vector3 MouseDirection = Vector3.Normalize(FarPoint - NearPoint);
            Vector3 GroundPosition;
            if (ActiveMap.CastGroundRay(NearPoint, MouseDirection, Vector3.Distance(NearPoint, FarPoint), out GroundPosition))
            {
                return GroundPosition;
            }

            return NearPoint + MouseDirection * PlaceDistanceWithoutGround;
        }

        protected void Update(GameTime gameTime)
        {
            KeyboardHelper.UpdateKeyboardStatus();
            ActiveMap.Update(gameTime);
            UpdateTrackMarkers();
            KeyboardHelper.PlayerStateLast = Keyboard.GetState();
        }

        /// <summary>
        /// Writes the markers dragged since the last frame into the track, then puts the width markers back on their links, whose ends may have moved.
        /// </summary>
        public void UpdateTrackMarkers()
        {
            foreach (TrackWidthMarker ActiveWidthMarker in ListTrackWidthMarker)
            {
                if (ActiveWidthMarker.UpdateLinkWidth())
                {
                    HasTrackChanged = true;
                }
            }

            foreach (TrackObjectMarker ActiveObjectMarker in ListTrackObjectMarker)
            {
                if (ActiveObjectMarker.UpdateTrackObject())
                {
                    HasTrackChanged = true;
                }
            }

            foreach (TrackWidthMarker ActiveWidthMarker in ListTrackWidthMarker)
            {
                ActiveWidthMarker.PlaceOnLink();
            }
        }

        protected void Draw(CustomSpriteBatch g)
        {
            ActiveMap.DrawMapOnViewport(g);

            if (ActiveMap.Layout != null)
            {
                DrawTrackLayout(g);
            }
        }

        /// <summary>
        /// The track is drawn over the scenery, so that the links and markers under the ground or behind it can still be picked.
        /// </summary>
        private void DrawTrackLayout(CustomSpriteBatch g)
        {
            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.DepthStencilState = DepthStencilState.None;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;

            LayoutDrawer.Draw(ActiveMap.Layout, SelectedTrackLink, ActiveCamera.View, ActiveCamera.Projection);

            foreach (TrackObjectMarker ActiveObjectMarker in ListTrackObjectMarker)
            {
                ActiveObjectMarker.Draw(g, ActiveCamera.View);
            }

            foreach (TrackWidthMarker ActiveWidthMarker in ListTrackWidthMarker)
            {
                ActiveWidthMarker.Draw(g, ActiveCamera.View);
            }

            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        }

        /// <summary>
        /// The marker under the mouse closest to the camera, width markers first since they sit on the links of the objects, or null.
        /// </summary>
        public Object3D GetTrackMarkerUnderMouse(int MouseX, int MouseY)
        {
            Object3D ClosestMarker = null;
            float ClosestDistance = float.MaxValue;
            Vector3 CameraPosition = Matrix.Invert(ActiveCamera.View).Translation;

            foreach (TrackWidthMarker ActiveWidthMarker in ListTrackWidthMarker)
            {
                if (ActiveWidthMarker.CollideWithMouse(MouseX, MouseY, ControlViewport, ActiveCamera.View, ActiveCamera.Projection, Matrix.Identity))
                {
                    float Distance = Vector3.Distance(CameraPosition, ActiveWidthMarker.Position);
                    if (Distance < ClosestDistance)
                    {
                        ClosestMarker = ActiveWidthMarker;
                        ClosestDistance = Distance;
                    }
                }
            }

            if (ClosestMarker != null)
            {
                return ClosestMarker;
            }

            foreach (TrackObjectMarker ActiveObjectMarker in ListTrackObjectMarker)
            {
                if (ActiveObjectMarker.CollideWithMouse(MouseX, MouseY, ControlViewport, ActiveCamera.View, ActiveCamera.Projection, Matrix.Identity))
                {
                    float Distance = Vector3.Distance(CameraPosition, ActiveObjectMarker.Position);
                    if (Distance < ClosestDistance)
                    {
                        ClosestMarker = ActiveObjectMarker;
                        ClosestDistance = Distance;
                    }
                }
            }

            return ClosestMarker;
        }
    }
}
