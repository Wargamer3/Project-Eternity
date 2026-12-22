using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// The handle of one of a link's four widths, at the corner of the link's trapezoid. Dragging it sets the width to the distance
    /// from the link's end along the link's horizontal perpendicular, and the handle goes back on that line.
    /// </summary>
    public class TrackWidthMarker : Object3DColored
    {
        public enum LinkWidths { StartLeft, StartRight, EndLeft, EndRight }

        /// <summary>
        /// Half the marker's side, in world units.
        /// </summary>
        private const float MarkerHalfSize = 6f;

        public readonly RaceTrackLink TrackLink;
        public readonly LinkWidths LinkWidth;
        private Vector3 PlacedPosition;

        public TrackWidthMarker(GraphicsDevice g, Matrix Projection, RaceTrackLink TrackLink, LinkWidths LinkWidth)
            : base(g, Projection, TrackMarkerCube.CreateVertices(Color.Yellow))
        {
            this.TrackLink = TrackLink;
            this.LinkWidth = LinkWidth;

            Scale(new Vector3(MarkerHalfSize));
            PlaceOnLink();
        }

        /// <summary>
        /// Puts the marker on its corner of the link, unturned since a width has no direction.
        /// </summary>
        public void PlaceOnLink()
        {
            System.Numerics.Vector3 Corner = GetLinkEndLocation() + GetSideDirection() * GetWidth();
            SetRotation(Matrix.Identity);
            Teleport(TrackEditorSpace.ToWorldUnits(Corner));
            PlacedPosition = Position;
        }

        /// <summary>
        /// Sets the width from where the marker was dragged since it was last placed, then puts it back on its corner. Returns whether it moved.
        /// </summary>
        public bool UpdateLinkWidth()
        {
            if (Position == PlacedPosition)
            {
                return false;
            }

            System.Numerics.Vector3 DraggedLocation = TrackEditorSpace.ToSimulationUnits(Position);
            float DraggedWidth = System.Numerics.Vector3.Dot(DraggedLocation - GetLinkEndLocation(), GetSideDirection());
            SetWidth(MathF.Max(0f, DraggedWidth));
            PlaceOnLink();

            return true;
        }

        private System.Numerics.Vector3 GetLinkEndLocation()
        {
            if (LinkWidth == LinkWidths.EndLeft || LinkWidth == LinkWidths.EndRight)
            {
                return TrackLink.EndObject.Location;
            }

            return TrackLink.StartObject.Location;
        }

        /// <summary>
        /// The link's perpendicular points to the side of its Left widths.
        /// </summary>
        private System.Numerics.Vector3 GetSideDirection()
        {
            if (LinkWidth == LinkWidths.StartLeft || LinkWidth == LinkWidths.EndLeft)
            {
                return TrackLink.GetPerpendicular();
            }

            return -TrackLink.GetPerpendicular();
        }

        private float GetWidth()
        {
            switch (LinkWidth)
            {
                case LinkWidths.StartLeft:
                    return TrackLink.StartLeftWidth;

                case LinkWidths.StartRight:
                    return TrackLink.StartRightWidth;

                case LinkWidths.EndLeft:
                    return TrackLink.EndLeftWidth;
            }

            return TrackLink.EndRightWidth;
        }

        private void SetWidth(float Width)
        {
            switch (LinkWidth)
            {
                case LinkWidths.StartLeft:
                    TrackLink.StartLeftWidth = Width;
                    break;

                case LinkWidths.StartRight:
                    TrackLink.StartRightWidth = Width;
                    break;

                case LinkWidths.EndLeft:
                    TrackLink.EndLeftWidth = Width;
                    break;

                case LinkWidths.EndRight:
                    TrackLink.EndRightWidth = Width;
                    break;
            }
        }
    }
}
