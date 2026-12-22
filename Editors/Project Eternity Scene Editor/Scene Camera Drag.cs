using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Moves a camera of the scene with the mouse. The picture follows the mouse, as if it was held by it.
    /// </summary>
    public sealed class SceneCameraDrag
    {
        public enum CameraMoves { Orbit, Look, Pan }

        // Straight up or down the camera would lose its bearings.
        private const float SteepestAngle = 1.553f;
        private const float WheelStep = 0.9f;
        private const float ClosestDistance = 0.05f;
        public readonly string CameraName;
        public bool PositionMoved;
        public bool TargetMoved;
        private readonly int CanvasHeight;
        private readonly SceneCameraPose ShownPose;
        private readonly SceneCameraPose KeyedPose;
        private Vector3 StartPosition;
        private Vector3 StartTarget;
        private Vector2 StartMouse;
        private Vector2 LastMouse;
        private CameraMoves Move;
        private Vector3 _Position;
        private Vector3 _Target;

        public Vector3 Position
        {
            get
            {
                return _Position;
            }
        }

        public Vector3 Target
        {
            get
            {
                return _Target;
            }
        }

        public SceneCameraDrag(string CameraName, int CanvasHeight, SceneCameraPose ShownPose, SceneCameraPose KeyedPose, Vector2 Mouse)
        {
            this.CameraName = CameraName;
            this.CanvasHeight = CanvasHeight;
            this.ShownPose = ShownPose;
            this.KeyedPose = KeyedPose;
            _Position = ShownPose.Position;
            _Target = ShownPose.Target;
            if (Vector3.Distance(_Position, _Target) < 0.01f)
            {
                _Target = Position + Vector3.Forward;
            }

            StartPosition = _Position;
            StartTarget = _Target;
            StartMouse = Mouse;
            LastMouse = Mouse;
        }

        public void MoveTo(Vector2 Mouse, CameraMoves NextMove)
        {
            if (Move != NextMove)
            {
                StartPosition = _Position;
                StartTarget = _Target;
                StartMouse = LastMouse;
                Move = NextMove;
            }

            LastMouse = Mouse;
            Vector3 Sight = StartTarget - StartPosition;
            float Distance = Sight.Length();
            Vector3 Forward = Sight / Distance;
            Vector3 Right = Vector3.Cross(Forward, Vector3.Up);
            if (Right.LengthSquared() < 0.0001f)
            {
                Right = Vector3.Cross(Forward, Vector3.Backward);
            }

            Right.Normalize();
            Vector3 Up = Vector3.Cross(Right, Forward);
            // A tilted camera shows the way the mouse goes tilted too.
            Matrix Tilt = Matrix.CreateFromAxisAngle(Forward, MathHelper.ToRadians(ShownPose.Roll));
            Vector2 MousePath = Mouse - StartMouse;
            Vector3 PicturePath = Vector3.TransformNormal(Right, Tilt) * MousePath.X - Vector3.TransformNormal(Up, Tilt) * MousePath.Y;
            float PixelSize = Convert.ToSingle(2 * Math.Tan(MathHelper.ToRadians(Math.Clamp(ShownPose.FieldOfView, 10, 120)) / 2) / CanvasHeight);
            float PathRight = Vector3.Dot(PicturePath, Right);
            float PathUp = Vector3.Dot(PicturePath, Up);
            _Position = StartPosition;
            _Target = StartTarget;
            switch (Move)
            {
                case CameraMoves.Orbit:
                    float OrbitSpeed = MathHelper.Pi / CanvasHeight;
                    _Position = StartTarget - TurnDirection(Forward, -PathRight * OrbitSpeed, PathUp * OrbitSpeed) * Distance;
                    PositionMoved = true;
                    break;

                case CameraMoves.Look:
                    _Target = StartPosition + TurnDirection(Forward, PathRight * PixelSize, -PathUp * PixelSize) * Distance;
                    TargetMoved = true;
                    break;

                case CameraMoves.Pan:
                    Vector3 Displacement = -PicturePath * PixelSize * Distance;
                    _Position += Displacement;
                    _Target += Displacement;
                    PositionMoved = true;
                    TargetMoved = true;
                    break;
            }
        }

        /// <summary>
        /// Turns a direction to the left and upwards, by angles in radians.
        /// </summary>
        private static Vector3 TurnDirection(Vector3 Direction, float LeftAngle, float UpAngle)
        {
            double Heading = Math.Atan2(-Direction.X, -Direction.Z) + LeftAngle;
            double Slope = Math.Clamp(Math.Asin(Math.Clamp(Direction.Y, -1, 1)) + UpAngle, -SteepestAngle, SteepestAngle);
            double Level = Math.Cos(Slope);
            return new Vector3(Convert.ToSingle(-Math.Sin(Heading) * Level), Convert.ToSingle(Math.Sin(Slope)), Convert.ToSingle(-Math.Cos(Heading) * Level));
        }

        /// <summary>
        /// Brings the camera closer to its target, or farther for negative steps.
        /// </summary>
        public void Approach(float WheelSteps)
        {
            Vector3 Sight = _Target - _Position;
            float Distance = Sight.Length();
            float NextDistance = Math.Max(Math.Min(Distance, ClosestDistance), Distance * Convert.ToSingle(Math.Pow(WheelStep, WheelSteps)));
            _Position = _Target - Sight / Distance * NextDistance;
            PositionMoved = true;
        }

        /// <summary>
        /// The position to key. A camera following an object keeps following it: only what the mouse changed is added to its keys.
        /// </summary>
        public string GetPositionCoordinates()
        {
            return SceneCoordinates.Write(KeyedPose.Position + _Position - ShownPose.Position);
        }

        public string GetTargetCoordinates()
        {
            return SceneCoordinates.Write(KeyedPose.Target + _Target - ShownPose.Target);
        }
    }
}
