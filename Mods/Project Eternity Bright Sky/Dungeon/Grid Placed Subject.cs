using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A photo subject where its part stands.
    /// </summary>
    public class GridPlacedSubject
    {
        public const float NoHit = -1f;

        /// <summary>
        /// InScreenFunc: how far before the camera the look into the picture starts.
        /// </summary>
        private const float RayStart = 1f;

        public readonly GridMapSubject Definition;

        /// <summary>
        /// The part GridFloor.GetRoomPart gives, or empty.
        /// </summary>
        public readonly string PartName;
        private readonly Matrix World;

        public GridPlacedSubject(GridMapSubject Definition, Matrix World, string PartName)
        {
            this.Definition = Definition;
            this.World = World;
            this.PartName = PartName;
        }

        /// <summary>
        /// How far from the camera the middle of the picture meets the box, or NoHit.
        /// </summary>
        public float GetHitDistance(Vector3 CameraPosition, Vector3 CameraDirection)
        {
            if (Definition.Angle > 0f)
            {
                Vector3 ToSubject = Vector3.Normalize(World.Translation - CameraPosition);
                Vector3 SubjectFront = -Vector3.Normalize(new Vector3(World.M31, World.M32, World.M33));
                if (Vector3.Dot(ToSubject, SubjectFront) < (float)Math.Cos(Definition.Angle))
                {
                    return NoHit;
                }
            }

            Matrix ToBox = Matrix.Invert(World);
            Vector3 Start = Vector3.Transform(CameraPosition + CameraDirection * RayStart, ToBox);
            Vector3 Way = Vector3.Transform(CameraPosition + CameraDirection * Definition.Range, ToBox) - Start;
            float Enter = float.MinValue;
            float Leave = float.MaxValue;
            if (!Cut(Start.X, Way.X, Definition.Box.Min.X, Definition.Box.Max.X, ref Enter, ref Leave)
                || !Cut(Start.Y, Way.Y, Definition.Box.Min.Y, Definition.Box.Max.Y, ref Enter, ref Leave)
                || !Cut(Start.Z, Way.Z, Definition.Box.Min.Z, Definition.Box.Max.Z, ref Enter, ref Leave))
            {
                return NoHit;
            }

            float Hit = Enter;
            if (Hit <= 0f)
            {
                Hit = Leave;
            }

            if (Hit <= 0f || Hit >= 1f)
            {
                return NoHit;
            }

            return RayStart + (Definition.Range - RayStart) * Hit;
        }

        /// <summary>
        /// Keeps what is between two sides of the box of the way through it. False when nothing is left.
        /// </summary>
        private static bool Cut(float Start, float Way, float Minimum, float Maximum, ref float Enter, ref float Leave)
        {
            if (Way == 0f)
            {
                return Start > Minimum && Start < Maximum;
            }

            float First = (Minimum - Start) / Way;
            float Second = (Maximum - Start) / Way;
            Enter = Math.Max(Enter, Math.Min(First, Second));
            Leave = Math.Min(Leave, Math.Max(First, Second));
            return Enter < Leave;
        }
    }
}
