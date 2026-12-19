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
        public RacingMap ActiveMap;
        public TrackLayoutDrawer LayoutDrawer;
        public RaceTrackLink SelectedTrackLink;
        public readonly List<TrackObjectMarker> ListTrackObjectMarker;
        public readonly List<TrackWidthMarker> ListTrackWidthMarker;
        public bool HasTrackChanged;

        public RacingMapViewerControl()
        {
            ListTrackObjectMarker = new List<TrackObjectMarker>();
            ListTrackWidthMarker = new List<TrackWidthMarker>();

            DoUpdate = Update;
            DoDraw = Draw;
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
        private void UpdateTrackMarkers()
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
                if (ActiveWidthMarker.CollideWithMouse(MouseX, MouseY, GraphicsDevice.Viewport, ActiveCamera.View, ActiveCamera.Projection, Matrix.Identity))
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
                if (ActiveObjectMarker.CollideWithMouse(MouseX, MouseY, GraphicsDevice.Viewport, ActiveCamera.View, ActiveCamera.Projection, Matrix.Identity))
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
