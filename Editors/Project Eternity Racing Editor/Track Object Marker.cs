using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// The handle of a track object in the viewport, with an arrow the way the object faces. Moving it moves the object, with the ends of its links,
    /// and turning it turns the object.
    /// </summary>
    public class TrackObjectMarker : Object3DColored
    {
        /// <summary>
        /// Half the marker's side, in world units.
        /// </summary>
        private const float MarkerHalfSize = 10f;
        /// <summary>
        /// Heights over the ground the original tracks usually place each type at, in simulation units.
        /// </summary>
        private const float PathNodeHeight = 650f;
        private const float CheckpointHeight = 430f;
        private const float WeaponGateHeight = 300f;
        private const float RepairBayHeight = 400f;
        private const float PlayerStartHeight = 304f;

        public readonly RaceTrackObject TrackObject;
        private Vector3 PlacedPosition;
        private Matrix PlacedRotation;

        public TrackObjectMarker(GraphicsDevice g, Matrix Projection, RaceTrackObject TrackObject)
            : base(g, Projection, TrackMarkerCube.CreateOrientedVertices(GetMarkerColor(TrackObject.ObjectType)))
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
        /// How high over the ground an object of the type is placed, in world units.
        /// </summary>
        public static float GetGroundHeight(RaceTrackObject.ObjectTypes ObjectType)
        {
            switch (ObjectType)
            {
                case RaceTrackObject.ObjectTypes.Checkpoint:
                    return CheckpointHeight / ShipSimulationSpace.UnitsPerWorldUnit;

                case RaceTrackObject.ObjectTypes.WeaponGate:
                    return WeaponGateHeight / ShipSimulationSpace.UnitsPerWorldUnit;

                case RaceTrackObject.ObjectTypes.RepairBay:
                    return RepairBayHeight / ShipSimulationSpace.UnitsPerWorldUnit;

                case RaceTrackObject.ObjectTypes.PlayerStart:
                    return PlayerStartHeight / ShipSimulationSpace.UnitsPerWorldUnit;
            }

            return PathNodeHeight / ShipSimulationSpace.UnitsPerWorldUnit;
        }

        /// <summary>
        /// Puts the marker where its object is, turned as it is.
        /// </summary>
        public void PlaceOnTrackObject()
        {
            System.Numerics.Vector3 AxisX;
            System.Numerics.Vector3 AxisY;
            System.Numerics.Vector3 AxisZ;
            TrackObject.GetAxes(out AxisX, out AxisY, out AxisZ);
            Matrix ObjectRotation = Matrix.Identity;
            ObjectRotation.Forward = TrackEditorSpace.ToWorldAxes(AxisX);
            ObjectRotation.Right = TrackEditorSpace.ToWorldAxes(AxisY);
            ObjectRotation.Down = TrackEditorSpace.ToWorldAxes(AxisZ);

            SetRotation(ObjectRotation);
            Teleport(TrackEditorSpace.ToWorldUnits(TrackObject.Location));
            PlacedPosition = Position;
            PlacedRotation = Rotation;
        }

        /// <summary>
        /// Moves and turns the object as the marker was since it was last placed. Returns whether it changed.
        /// </summary>
        public bool UpdateTrackObject()
        {
            bool HasMoved = Position != PlacedPosition;
            bool HasTurned = Rotation != PlacedRotation;

            if (HasMoved)
            {
                TrackObject.SetLocation(TrackEditorSpace.ToSimulationUnits(Position));
                PlacedPosition = Position;
            }

            if (HasTurned)
            {
                TrackObject.SetAxes(TrackEditorSpace.ToSimulationAxes(Rotation.Forward), TrackEditorSpace.ToSimulationAxes(Rotation.Right), TrackEditorSpace.ToSimulationAxes(Rotation.Down));
                PlacedRotation = Rotation;
            }

            return HasMoved || HasTurned;
        }
    }
}
