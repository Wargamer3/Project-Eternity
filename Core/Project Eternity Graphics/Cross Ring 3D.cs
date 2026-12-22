using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    public class CrossRing3D : IObject3D
    {
        private const float RingRadius = 10f;
        /// <summary>
        /// Angle between the two points the ring's direction on the screen is measured from, in radians.
        /// </summary>
        private const float TurnMeasureAngle = 0.01f;
        /// <summary>
        /// Least pixels the mouse moves for a radian, where the ring's picked point moves toward the camera.
        /// </summary>
        private const float MinimumPixelsPerRadian = 30f;

        public Ring3D RingX;
        public Ring3D RingY;
        public Ring3D RingZ;

        private Ring3D SelectedRing;
        private float PickedAngle;

        public CrossRing3D(GraphicsDevice g, Matrix Projection)
        {
            RingX = new Ring3D(g, Projection, Color.Blue);
            RingX.Scale(new Vector3(RingRadius));

            RingY = new Ring3D(g, Projection, Color.Yellow);
            RingY.Scale(new Vector3(RingRadius));
            RingY.Rotate(0f, 0f, MathHelper.ToRadians(90f));

            RingZ = new Ring3D(g, Projection, Color.Red);
            RingZ.Scale(new Vector3(RingRadius));
            RingZ.Rotate(MathHelper.ToRadians(90f), MathHelper.ToRadians(90f), 0f);
        }

        public void SetProjection(Matrix Projection)
        {
            RingX.SetProjection(Projection);
            RingY.SetProjection(Projection);
            RingZ.SetProjection(Projection);
        }

        public void Rotate(float TotalYaw, float TotalPitch, float TotalRoll)
        {
            RingX.Rotate(TotalYaw, TotalPitch, TotalRoll);
            RingY.Rotate(TotalYaw, TotalPitch, TotalRoll);
            RingZ.Rotate(TotalYaw, TotalPitch, TotalRoll);
        }

        public void Scale(Vector3 TotalScale)
        {
            RingX.Scale(TotalScale);
            RingY.Scale(TotalScale);
            RingZ.Scale(TotalScale);
        }

        public void Teleport(Vector3 Destination)
        {
            RingX.Teleport(Destination);
            RingY.Teleport(Destination);
            RingZ.Teleport(Destination);
        }

        /// <summary>
        /// Puts the rings around the position, at the given scale of their base size.
        /// </summary>
        public void Place(Vector3 Destination, float RingScale)
        {
            Position = Destination;
            Size = new Vector3(RingRadius * RingScale);
        }

        public void Draw(CustomSpriteBatch g, Matrix View)
        {
            RingX.Draw(g, View);
            RingY.Draw(g, View);
            RingZ.Draw(g, View);
        }

        public Vector3 Position
        {
            get
            {
                return RingX.Position;
            }

            set
            {
                RingX.Position = value;
                RingY.Position = value;
                RingZ.Position = value;
            }
        }

        public Vector3 Direction
        {
            get
            {
                return RingX.Direction;
            }

            set
            {
                RingX.Direction = value;
                RingY.Direction = value;
                RingZ.Direction = value;
            }
        }

        public Vector3 Size
        {
            get
            {
                return RingX.Size;
            }

            set
            {
                RingX.Size = value;
                RingY.Size = value;
                RingZ.Size = value;
            }
        }

        private void ResetRingsColors()
        {
            if (SelectedRing == RingX)
            {
                RingX.ChangeColor(Color.CornflowerBlue);
            }
            else
            {
                RingX.ChangeColor(Color.Blue);
            }

            if (SelectedRing == RingY)
            {
                RingY.ChangeColor(Color.NavajoWhite);
            }
            else
            {
                RingY.ChangeColor(Color.Yellow);
            }

            if (SelectedRing == RingZ)
            {
                RingZ.ChangeColor(Color.IndianRed);
            }
            else
            {
                RingZ.ChangeColor(Color.Red);
            }
        }

        public bool RingXCollideWithMouse(int MouseX, int MouseY, Viewport ActiveViewport, Matrix View, Matrix Projection)
        {
            return RingX.CollideRingWithMouse(MouseX, MouseY, ActiveViewport, View, Projection, out PickedAngle);
        }

        public bool RingYCollideWithMouse(int MouseX, int MouseY, Viewport ActiveViewport, Matrix View, Matrix Projection)
        {
            return RingY.CollideRingWithMouse(MouseX, MouseY, ActiveViewport, View, Projection, out PickedAngle);
        }

        public bool RingZCollideWithMouse(int MouseX, int MouseY, Viewport ActiveViewport, Matrix View, Matrix Projection)
        {
            return RingZ.CollideRingWithMouse(MouseX, MouseY, ActiveViewport, View, Projection, out PickedAngle);
        }

        public void SelectRingX()
        {
            SelectedRing = RingX;
            ResetRingsColors();
        }

        public void SelectRingY()
        {
            SelectedRing = RingY;
            ResetRingsColors();
        }

        public void SelectRingZ()
        {
            SelectedRing = RingZ;
            ResetRingsColors();
        }

        /// <summary>
        /// Moves the selected ring's picked point along the ring as far as the mouse moved along it on the screen. Returns the angle it turned, in radians.
        /// </summary>
        public float TurnSelectedRing(int MouseX, int MouseY, int OldMouseX, int OldMouseY, Viewport ActiveViewport, Matrix View, Matrix Projection)
        {
            Vector3 PickedPoint = SelectedRing.GetScreenPoint(PickedAngle, ActiveViewport, View, Projection);
            Vector3 NextPoint = SelectedRing.GetScreenPoint(PickedAngle + TurnMeasureAngle, ActiveViewport, View, Projection);
            Vector2 PixelsPerRadian = new Vector2(NextPoint.X - PickedPoint.X, NextPoint.Y - PickedPoint.Y) / TurnMeasureAngle;
            Vector2 MouseMovement = new Vector2(MouseX - OldMouseX, MouseY - OldMouseY);
            float TurnedAngle = Vector2.Dot(MouseMovement, PixelsPerRadian)
                / MathHelper.Max(PixelsPerRadian.LengthSquared(), MinimumPixelsPerRadian * MinimumPixelsPerRadian);

            PickedAngle += TurnedAngle;

            return TurnedAngle;
        }

        public Vector3 GetSelectedAxis()
        {
            return SelectedRing.Axis;
        }

        public void UnSelectRing()
        {
            SelectedRing = null;
            ResetRingsColors();
        }
    }
}
