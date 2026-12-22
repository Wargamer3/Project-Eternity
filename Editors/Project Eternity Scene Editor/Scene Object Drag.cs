using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Moves an object of the scene with the mouse: along the ground, or up and down.
    /// The camera is the one of the moment the drag started, so a camera following the object doesn't run away with it.
    /// </summary>
    public sealed class SceneObjectDrag
    {
        // Under this slope the ground is seen edge-on and the object only slides sideways.
        private const float LowestGroundSlope = 0.1f;
        private const float FarthestReach = 10;
        private readonly Viewport Canvas;
        private readonly Matrix View;
        private readonly Matrix Projection;
        private readonly Matrix HolderWorld;
        private readonly Vector3 Eye;
        private Vector3 StartPosition;
        private Vector3 Position;
        // The point of the scene the mouse holds; it stays under the mouse during the drag.
        private Vector3 HeldPoint;
        private Vector2 StartMouse;
        private Vector2 LastMouse;
        private bool Vertical;

        public SceneObjectDrag(Rectangle Canvas, Matrix View, Matrix Projection, Vector3 ObjectPosition, Matrix HolderWorld, Vector2 Mouse)
        {
            this.Canvas = new Viewport(Canvas);
            this.View = View;
            this.Projection = Projection;
            this.HolderWorld = HolderWorld;
            Eye = Matrix.Invert(View).Translation;
            StartPosition = ObjectPosition;
            Position = ObjectPosition;
            StartMouse = Mouse;
            LastMouse = Mouse;
            HeldPoint = ObjectPosition;
            // The middle of a large set can be behind the camera; the ground under the mouse is held instead.
            if (Vector3.Transform(ObjectPosition, View).Z > -0.01f)
            {
                Ray MouseRay = GetMouseRay(Mouse);
                float Distance = Math.Max(1, Vector3.Distance(Eye, ObjectPosition));
                float GroundDistance = (ObjectPosition.Y - Eye.Y) / MouseRay.Direction.Y;
                if (Math.Abs(MouseRay.Direction.Y) > LowestGroundSlope && GroundDistance > 0)
                {
                    Distance = GroundDistance;
                }

                HeldPoint = MouseRay.Position + MouseRay.Direction * Distance;
            }
        }

        private Ray GetMouseRay(Vector2 Mouse)
        {
            Vector3 Near = Canvas.Unproject(new Vector3(Mouse, 0), Projection, View, Matrix.Identity);
            Vector3 Far = Canvas.Unproject(new Vector3(Mouse, 1), Projection, View, Matrix.Identity);
            return new Ray(Near, Vector3.Normalize(Far - Near));
        }

        /// <summary>
        /// Moves the object to the mouse. A mouse pointing at the sky or at the far distance leaves it where it is.
        /// </summary>
        public void MoveTo(Vector2 Mouse, bool MovesVertically)
        {
            if (Vertical != MovesVertically)
            {
                HeldPoint += Position - StartPosition;
                StartPosition = Position;
                StartMouse = LastMouse;
                Vertical = MovesVertically;
            }

            LastMouse = Mouse;
            Vector3 ScreenPoint = Canvas.Project(HeldPoint, Projection, View, Matrix.Identity);
            Ray MouseRay = GetMouseRay(new Vector2(ScreenPoint.X, ScreenPoint.Y) + Mouse - StartMouse);
            Vector3 Sight = HeldPoint - Eye;
            float HeldDistance = Sight.Length();
            Vector3 PlaneNormal = Vector3.Up;
            if (Vertical || Math.Abs(Sight.Y) < HeldDistance * LowestGroundSlope)
            {
                PlaneNormal = new Vector3(Sight.X, 0, Sight.Z);
                if (PlaneNormal.LengthSquared() < 0.0001f)
                {
                    return;
                }

                PlaneNormal.Normalize();
            }

            float Approach = Vector3.Dot(MouseRay.Direction, PlaneNormal);
            if (Math.Abs(Approach) < 0.0001f)
            {
                return;
            }

            float Distance = Vector3.Dot(HeldPoint - MouseRay.Position, PlaneNormal) / Approach;
            if (Distance <= 0 || Distance > HeldDistance * FarthestReach)
            {
                return;
            }

            Vector3 Displacement = MouseRay.Position + MouseRay.Direction * Distance - HeldPoint;
            if (Vertical)
            {
                Displacement.X = 0;
                Displacement.Z = 0;
            }
            else
            {
                Displacement.Y = 0;
            }

            Position = StartPosition + Displacement;
        }

        /// <summary>
        /// The position as a scene key writes it, in the space of the model holding the object.
        /// </summary>
        public string GetCoordinates()
        {
            return SceneCoordinates.Write(Vector3.Transform(Position, Matrix.Invert(HolderWorld)));
        }
    }
}
