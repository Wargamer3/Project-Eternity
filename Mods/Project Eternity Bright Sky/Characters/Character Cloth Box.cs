using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CBound: a box on a frame of the character, whose inner ellipsoid keeps the cloth's points out. It lies between two points of its frame.
    /// </summary>
    public class CharacterClothBox
    {
        private const float SmallestSpan = 0.000000000001f;

        public readonly string NodeName;
        public readonly float Friction;

        private readonly Vector3 Up;
        private readonly Vector3 From;
        private readonly Vector3 To;
        private readonly Vector3 Extent;
        private Vector3 Center;
        private Vector3 AxisX;
        private Vector3 AxisY;
        private Vector3 AxisZ;

        public CharacterClothBox(string NodeName, Vector3 Up, Vector3 From, Vector3 To, Vector3 Extent, float Friction)
        {
            this.NodeName = NodeName;
            this.Up = Up;
            this.From = From;
            this.To = To;
            this.Extent = Extent;
            this.Friction = Friction;
            Center = Vector3.Zero;
            AxisX = Vector3.UnitX;
            AxisY = Vector3.UnitY;
            AxisZ = Vector3.UnitZ;
        }

        /// <summary>
        /// UpDateDir: the box follows its frame, its depth along the two points.
        /// </summary>
        public void Place(Matrix FrameWorld)
        {
            Vector3 WorldFrom = Vector3.Transform(From, FrameWorld);
            Vector3 WorldTo = Vector3.Transform(To, FrameWorld);
            Vector3 Span = WorldFrom - WorldTo;
            Vector3 Side = Vector3.Cross(Vector3.TransformNormal(Up, FrameWorld), Span);
            Center = (WorldFrom + WorldTo) / 2f;
            if (Side.LengthSquared() < SmallestSpan || Span.LengthSquared() < SmallestSpan)
            {
                return;
            }

            AxisX = Vector3.Normalize(Side);
            AxisZ = Vector3.Normalize(Span);
            AxisY = Vector3.Cross(AxisZ, AxisX);
        }

        /// <summary>
        /// InCheck: whether the point is inside, and where on the ellipsoid it then goes.
        /// </summary>
        public bool PushOut(Vector3 Point, out Vector3 PushedPoint)
        {
            PushedPoint = Point;
            Vector3 Offset = Point - Center;
            Vector3 Local = new Vector3(Vector3.Dot(Offset, AxisX), Vector3.Dot(Offset, AxisY), Vector3.Dot(Offset, AxisZ));
            if (Math.Abs(Local.X) > Extent.X || Math.Abs(Local.Y) > Extent.Y || Math.Abs(Local.Z) > Extent.Z)
            {
                return false;
            }

            Vector3 Scaled = new Vector3(GetShare(Local.X, Extent.X), GetShare(Local.Y, Extent.Y), GetShare(Local.Z, Extent.Z));
            float Length = Scaled.Length();
            if (Length >= 1f)
            {
                return false;
            }

            Vector3 Surface = Extent;
            if (Length > 0f)
            {
                Surface = Scaled * Extent / Length;
            }

            PushedPoint = Center + AxisX * Surface.X + AxisY * Surface.Y + AxisZ * Surface.Z;
            return true;
        }

        private static float GetShare(float Value, float Size)
        {
            if (Size <= 0f)
            {
                return Value;
            }

            return Value / Size;
        }
    }
}
