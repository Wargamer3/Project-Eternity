using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.Core.Graphics
{
    public abstract class Camera3D
    {
        public const float DefaultFieldOfView = MathHelper.PiOver4;
        public const float DefaultNearPlane = 1;
        public const float DefaultFarPlane = 10000;

        public readonly float FieldOfView;
        public readonly float NearPlane;
        public readonly float FarPlane;
        public Matrix View;
        public Matrix Projection;
        public Matrix CameraRotation;
        public Vector3 CameraPosition3D;
        public Vector3 LookAtTarget;
        public Vector3 Forward => CameraRotation.Forward;
        public Vector3 Right => CameraRotation.Right;
        public Vector3 Up => CameraRotation.Up;

        public Camera3D(GraphicsDevice g)
            : this(g, DefaultFieldOfView, DefaultNearPlane, DefaultFarPlane)
        {
        }

        /// <param name="FieldOfView">Vertical field of view in radians.</param>
        public Camera3D(GraphicsDevice g, float FieldOfView, float NearPlane, float FarPlane)
        {
            this.FieldOfView = FieldOfView;
            this.NearPlane = NearPlane;
            this.FarPlane = FarPlane;
            CameraPosition3D = new Vector3(607, 500, 659);
            CameraRotation = Matrix.Identity;
            RotateCameraPitch((float)-Math.PI / 8f);
            RotateCameraYaw((float)-Math.PI / 4f);
            SetAspectRatio(g.Viewport.Width / (float)g.Viewport.Height);
        }

        public abstract void Update(GameTime gameTime);

        public virtual void SetAspectRatio(float AspectRatio)
        {
            Projection = Matrix.CreatePerspectiveFieldOfView(FieldOfView, AspectRatio, NearPlane, FarPlane);
        }

        public void MoveCamera(float Speed, Vector3 Direction)
        {
            CameraPosition3D += Speed * Direction;
        }

        public void MoveCameraFoward(float Speed)
        {
            MoveCamera(Speed, CameraRotation.Forward);
        }

        public void MoveCameraStrafe(float Speed)
        {
            MoveCamera(Speed, CameraRotation.Right);
        }

        public void MoveCameraUpward(float Speed)
        {
            MoveCamera(Speed, CameraRotation.Up);
        }

        public void RotateCameraPitch(float Pitch)
        {
            CameraRotation *= Matrix.CreateFromAxisAngle(CameraRotation.Right, Pitch);
        }

        public void RotateCameraYaw(float Yaw)
        {
            CameraRotation *= Matrix.CreateFromAxisAngle(new Vector3(0, -1, 0), Yaw);
        }

        public void RotateCameraRoll(float Roll)
        {
            CameraRotation *= Matrix.CreateFromAxisAngle(CameraRotation.Forward, Roll);
        }
    }

    public class FreeCamera : Camera3D
    {
        private MouseState MouseStateCurrent;
        private MouseState MouseStateLast;
        private const float FastSpeedMultiplier = 5f;
        /// <summary>
        /// Distance the camera moves in a second, in world units.
        /// </summary>
        public float CameraSpeed = 100f;

        public FreeCamera(GraphicsDevice g)
            : base(g)
        {
            CameraPosition3D = new Vector3(0, -150, 0f);
            CameraRotation = Matrix.Identity;
            RotateCameraPitch(2.9f);
        }

        public override void Update(GameTime gameTime)
        {
            CameraRotation.Forward = Vector3.Normalize(CameraRotation.Forward);
            CameraRotation.Up = Vector3.Normalize(CameraRotation.Up);
            CameraRotation.Right = Vector3.Normalize(CameraRotation.Right);

            MouseStateCurrent = Mouse.GetState();

            if (MouseStateCurrent.RightButton == ButtonState.Pressed)
            {
                RotateCameraPitch((MouseStateLast.Y - MouseStateCurrent.Y) / 100f);
                RotateCameraYaw((MouseStateLast.X - MouseStateCurrent.X) / 100f);
            }

            float MovedDistance = CameraSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (KeyboardHelper.KeyHold(Keys.LeftShift))
            {
                MovedDistance *= FastSpeedMultiplier;
            }

            if (KeyboardHelper.KeyHold(Keys.W))
            {
                MoveCameraFoward(MovedDistance);
            }
            if (KeyboardHelper.KeyHold(Keys.S))
            {
                MoveCameraFoward(-MovedDistance);
            }
            if (KeyboardHelper.KeyHold(Keys.A))
            {
                MoveCameraStrafe(-MovedDistance);
            }
            if (KeyboardHelper.KeyHold(Keys.D))
            {
                MoveCameraStrafe(MovedDistance);
            }
            if (KeyboardHelper.KeyHold(Keys.E))
            {
                MoveCameraUpward(MovedDistance);
            }
            if (KeyboardHelper.KeyHold(Keys.Q))
            {
                MoveCameraUpward(-MovedDistance);
            }
            MouseStateLast = MouseStateCurrent;

            Vector3 target = CameraPosition3D + CameraRotation.Forward;

            View = Matrix.CreateLookAt(CameraPosition3D, target, CameraRotation.Up);
        }
    }
}
