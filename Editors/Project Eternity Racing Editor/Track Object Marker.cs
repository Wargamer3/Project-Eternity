using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// The handle of a track object in the viewport. Moving it moves the object, with the ends of its links.
    /// </summary>
    public class TrackObjectMarker : Object3DColored
    {
        /// <summary>
        /// Half the marker's side, in world units.
        /// </summary>
        private const float MarkerHalfSize = 10f;

        public readonly RaceTrackObject TrackObject;
        private Vector3 PlacedPosition;

        public TrackObjectMarker(GraphicsDevice g, Matrix Projection, RaceTrackObject TrackObject)
            : base(g, Projection, TrackMarkerCube.CreateVertices(GetMarkerColor(TrackObject.ObjectType)))
        {
            this.TrackObject = TrackObject;

            Scale(new Vector3(MarkerHalfSize));
            PlaceOnTrackObject();
        }

        private static Color GetMarkerColor(RaceTrackObject.ObjectTypes ObjectType)
        {
            switch (ObjectType)
            {
                case RaceTrackObject.ObjectTypes.Checkpoint:
                    return Color.LimeGreen;

                case RaceTrackObject.ObjectTypes.WeaponGate:
                    return Color.Orange;

                case RaceTrackObject.ObjectTypes.RepairBay:
                    return Color.Cyan;

                case RaceTrackObject.ObjectTypes.PlayerStart:
                    return Color.RoyalBlue;
            }

            return Color.White;
        }

        /// <summary>
        /// Puts the marker where its object is.
        /// </summary>
        public void PlaceOnTrackObject()
        {
            Teleport(TrackEditorSpace.ToWorldUnits(TrackObject.Location));
            PlacedPosition = Position;
        }

        /// <summary>
        /// Moves the object where the marker was dragged since it was last placed. Returns whether it moved.
        /// </summary>
        public bool UpdateTrackObject()
        {
            if (Position == PlacedPosition)
            {
                return false;
            }

            TrackObject.SetLocation(TrackEditorSpace.ToSimulationUnits(Position));
            PlacedPosition = Position;

            return true;
        }
    }
}
