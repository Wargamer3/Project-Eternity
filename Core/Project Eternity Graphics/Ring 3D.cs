using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// A circle around its local X axis, to be picked and turned with the mouse. An angle on it goes from its local Y axis to its local Z axis.
    /// </summary>
    public class Ring3D : Object3DColored
    {
        private const int SegmentCount = 48;
        private const int VertexPerSegment = 24;
        /// <summary>
        /// Half the diagonal of the ring's square section, for an outer radius of 1.
        /// </summary>
        private const float SectionSize = 0.04f;
        private const float MiddleRadius = 1f - SectionSize;
        private const int PickingPointCount = 360;
        /// <summary>
        /// Farthest the mouse can be from the ring to pick it, in pixels.
        /// </summary>
        private const float PickingDistance = 8f;

        public Vector3 Axis
        {
            get
            {
                return RotationMatrix.Right;
            }
        }

        public Ring3D(GraphicsDevice g, Matrix Projection, Color RingColor)
            : base(g, Projection, null)
        {
            List<VertexPositionColor> ListVertex = new List<VertexPositionColor>(SegmentCount * VertexPerSegment);
            for (int S = 0; S < SegmentCount; ++S)
            {
                Vector3[] ArrayStartCorner = CreateSection(S * MathHelper.TwoPi / SegmentCount);
                Vector3[] ArrayEndCorner = CreateSection((S + 1) * MathHelper.TwoPi / SegmentCount);
                for (int C = 0; C < ArrayStartCorner.Length; ++C)
                {
                    int NextCorner = (C + 1) % ArrayStartCorner.Length;
                    ListVertex.Add(new VertexPositionColor(ArrayStartCorner[C], RingColor));
                    ListVertex.Add(new VertexPositionColor(ArrayStartCorner[NextCorner], RingColor));
                    ListVertex.Add(new VertexPositionColor(ArrayEndCorner[C], RingColor));
                    ListVertex.Add(new VertexPositionColor(ArrayEndCorner[C], RingColor));
                    ListVertex.Add(new VertexPositionColor(ArrayStartCorner[NextCorner], RingColor));
                    ListVertex.Add(new VertexPositionColor(ArrayEndCorner[NextCorner], RingColor));
                }
            }

            ArrayVertex = ListVertex.ToArray();
        }

        private static Vector3[] CreateSection(float Angle)
        {
            Vector3 Outward = GetOutwardDirection(Angle);
            Vector3 Middle = Outward * MiddleRadius;

            return new Vector3[]
            {
                Middle + Outward * SectionSize,
                Middle + Vector3.UnitX * SectionSize,
                Middle - Outward * SectionSize,
                Middle - Vector3.UnitX * SectionSize,
            };
        }

        private static Vector3 GetOutwardDirection(float Angle)
        {
            return new Vector3(0f, (float)Math.Cos(Angle), (float)Math.Sin(Angle));
        }

        public void ChangeColor(Color RingColor)
        {
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V] = new VertexPositionColor(ArrayVertex[V].Position, RingColor);
            }
        }

        /// <summary>
        /// Whether the ring is under the mouse, and the angle of its point there, the closest to the camera when its two sides are.
        /// </summary>
        public bool CollideRingWithMouse(int MouseX, int MouseY, Viewport ActiveViewport, Matrix View, Matrix Projection, out float PickedAngle)
        {
            Vector2 MousePosition = new Vector2(MouseX, MouseY);
            bool IsUnderMouse = false;
            float ClosestDepth = 1f;
            PickedAngle = 0f;

            for (int P = 0; P < PickingPointCount; ++P)
            {
                float Angle = P * MathHelper.TwoPi / PickingPointCount;
                Vector3 ScreenPoint = GetScreenPoint(Angle, ActiveViewport, View, Projection);
                float MouseDistance = Vector2.Distance(MousePosition, new Vector2(ScreenPoint.X, ScreenPoint.Y));

                if (MouseDistance <= PickingDistance && ScreenPoint.Z >= 0f && ScreenPoint.Z < ClosestDepth)
                {
                    IsUnderMouse = true;
                    ClosestDepth = ScreenPoint.Z;
                    PickedAngle = Angle;
                }
            }

            return IsUnderMouse;
        }

        /// <summary>
        /// The ring's point at the angle, in pixels, with its depth from 0 at the near plane to 1 at the far plane.
        /// </summary>
        public Vector3 GetScreenPoint(float Angle, Viewport ActiveViewport, Matrix View, Matrix Projection)
        {
            return ActiveViewport.Project(GetOutwardDirection(Angle) * MiddleRadius, Projection, View, WorldMatrix);
        }
    }
}
