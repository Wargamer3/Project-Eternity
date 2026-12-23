using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimFreeCamera : Camera3D
    {
        private readonly PlayerOverseer Owner;
        private HeightField StartingSurface;

        private float CameraSpeed = 100f;
        public float Yaw = MathHelper.ToRadians(11.5f);
        public float Pitch = MathHelper.ToRadians(45f);
        public float Distance = 255f;

        public LifeSimFreeCamera(GraphicsDevice g, PlayerOverseer Owner)
            : base(g)
        {
            this.Owner = Owner;
            CameraRotation = Matrix.Identity;
            RotateCameraPitch(2.9f);
            // A panel can draw with its new camera before its first update aims it.
            Aim(Owner.Cursor.WorldPosition);
        }

        public override void Update(GameTime gameTime)
        {
            WorldCursor Cursor = Owner.Cursor;
            Vector3 NextPosition = Cursor.LocalPosition;
            if (Owner.ActiveInputManager.InputUpHold())
            {
                NextPosition -= new Vector3(0, 0, CameraSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds);
            }
            else if (Owner.ActiveInputManager.InputDownHold())
            {
                NextPosition += new Vector3(0, 0, CameraSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds);
            }

            if (Owner.ActiveInputManager.InputLeftHold())
            {
                NextPosition -= new Vector3(CameraSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds, 0, 0);
            }
            else if (Owner.ActiveInputManager.InputRightHold())
            {
                NextPosition += new Vector3(CameraSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds, 0, 0);
            }

            MapInfo Here = Cursor.CurrentMapInfo;
            if (!Cursor.TryCross(NextPosition.X, NextPosition.Z, NextPosition.Y))
            {
                Vector3 Ground = MapCursor.ClampToChunk(CursorGround.From(NextPosition), Here, MapCursor.TileOf(Cursor.ActiveMap));
                Cursor.SetLocalPosition(new Vector3(Ground.X, Ground.Z, Ground.Y));
            }
            AimAtCursor();
        }

        internal void AimAtCursor()
        {
            WorldCursor Cursor = Owner.Cursor;
            MapInfo Chunk = Cursor.CurrentMapInfo;
            if (Chunk != null && Chunk.Heights != null && Chunk.Heights.Heights != null && Chunk.Heights != StartingSurface)
            {
                StartingSurface = Chunk.Heights;
                Vector3 Local = Cursor.LocalPosition;
                // A streamed cursor can arrive before its ground. Preserve elevated targets and excavated floors.
                if (StartingSurface.SampleGround(Local.X, Local.Z, Local.Y, out float Ground, out _, out _) && Local.Y < Ground)
                {
                    Local.Y = Ground;
                    Cursor.SetLocalPosition(Local);
                }
            }
            Aim(Cursor.WorldPosition);
        }

        public void Orbit(float MouseX, float MouseY)
        {
            Orbit(MouseX, MouseY, MathHelper.ToRadians(14f), MathHelper.ToRadians(80f));
        }

        internal void Orbit(float MouseX, float MouseY, float MinPitch, float MaxPitch)
        {
            Yaw -= MouseX * 0.005f;
            Pitch = MathHelper.Clamp(Pitch + MouseY * 0.005f, MinPitch, MaxPitch);
        }

        public static Vector3 GroundDirection(Vector2 Stick, float Yaw)
        {
            if (Stick.LengthSquared() > 1f)
            {
                Stick.Normalize();
            }
            float Sin = (float)System.Math.Sin(Yaw);
            float Cos = (float)System.Math.Cos(Yaw);
            return new Vector3(Cos * Stick.X + Sin * Stick.Y, 0f, -Sin * Stick.X + Cos * Stick.Y);
        }

        public void Aim(Vector3 Target)
        {
            Matrix Boom = Matrix.CreateTranslation(0f, Distance, 0f) * Matrix.CreateFromYawPitchRoll(Yaw, Pitch, 0f);
            CameraPosition3D = Boom.Translation + Target;
            LookAtTarget = Target;
            if (Pitch == 0f)
            {
                Vector3 Up = Vector3.TransformNormal(Vector3.Forward, Matrix.CreateRotationY(Yaw));
                View = Matrix.CreateLookAt(WorldAnchor.Render(CameraPosition3D), WorldAnchor.Render(Target), Up);
            }
            else
            {
                WorldAnchor.Look(this);
            }
        }

        public static void Frame(Camera3D Camera, Vector3 Target)
        {
            Frame(Camera, Target, 255f);
        }

        public static void Frame(Camera3D Camera, Vector3 Target, float Distance)
        {
            if (Camera == null)
            {
                return;
            }

            float YawRotation = MathHelper.ToRadians(11.5f);
            float PitchRotation = MathHelper.ToRadians(45f);
            Matrix FinalMatrix = Matrix.CreateTranslation(0, Distance, 0) * Matrix.CreateFromYawPitchRoll(YawRotation, PitchRotation, 0);
            Camera.CameraPosition3D = FinalMatrix.Translation + Target;
            Camera.LookAtTarget = Target;
            WorldAnchor.Look(Camera);
        }
    }
}
