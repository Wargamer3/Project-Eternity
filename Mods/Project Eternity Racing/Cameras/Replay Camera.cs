using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The camera of a replay, which shows the ship the replay follows from behind, from far behind, from a camera the player flies, or from beside
    /// the track, where it waits for the ship to come by and moves on once the ship has passed it. The world's up is the negative Y axis.
    /// </summary>
    public class RaceReplayCamera : Camera3D
    {
        private const float FreeLookSpeed = 1.5f;
        private const float FreeMoveSpeed = 40f;
        private const float FreeFastMultiplier = 4f;
        private const float MaxFreePitch = 1.5f;
        /// <summary>
        /// Seconds ahead of the ship, along the race it flew, where a track camera is placed.
        /// </summary>
        private const float TrackAheadTime = 2.5f;
        private const float TrackSideDistance = 22f;
        private const float TrackHeight = 8f;
        /// <summary>
        /// A track camera moves on once the ship is this far past it or away from it, in world units.
        /// </summary>
        private const float TrackMoveOnDistance = 140f;

        private readonly RaceReplayRun Run;
        private RaceReplayRun.CameraModes ActiveMode;
        private Vector3 TrackPosition;
        private bool HasTrackPosition;
        private int TrackShipIndex;
        private float FreeYaw;
        private float FreePitch;

        public RaceReplayCamera(GraphicsDevice g, RaceReplayRun Run)
            : base(g)
        {
            this.Run = Run;
            ActiveMode = RaceReplayRun.CameraModes.Chase;
            HasTrackPosition = false;
            TrackShipIndex = -1;
            CameraPosition3D = Vector3.Zero;
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vehicule WatchedShip = Run.GetWatchedShip();
            if (Run.CameraMode != ActiveMode)
            {
                if (Run.CameraMode == RaceReplayRun.CameraModes.Free)
                {
                    StartFreeFlight();
                }

                ActiveMode = Run.CameraMode;
                HasTrackPosition = false;
            }

            switch (ActiveMode)
            {
                case RaceReplayRun.CameraModes.Chase:
                    UpdateChase(WatchedShip, new Vector3(0f, 10f, -20f));
                    break;

                case RaceReplayRun.CameraModes.FarChase:
                    UpdateChase(WatchedShip, new Vector3(0f, 28f, -70f));
                    break;

                case RaceReplayRun.CameraModes.Free:
                    UpdateFree(DeltaTime);
                    break;

                case RaceReplayRun.CameraModes.Track:
                    UpdateTrack(WatchedShip);
                    break;
            }

            Matrix ViewToWorld = Matrix.Invert(View);
            CameraRotation = ViewToWorld;
            CameraRotation.Translation = Vector3.Zero;
        }

        private void UpdateChase(Vehicule WatchedShip, Vector3 CameraOffset)
        {
            Matrix ShipRotation = WatchedShip.Rotation;
            CameraPosition3D = WatchedShip.Position - Vector3.Transform(CameraOffset, ShipRotation);
            Vector3 TargetPosition = WatchedShip.Position - Vector3.Transform(new Vector3(0f, 5f, 0f), ShipRotation);

            View = Matrix.CreateLookAt(CameraPosition3D, TargetPosition, Vector3.Down);
        }

        /// <summary>
        /// A camera beside the track a little ahead of the ship, kept until the ship has passed it, looking at the ship.
        /// </summary>
        private void UpdateTrack(Vehicule WatchedShip)
        {
            bool IsShipPast = false;
            if (HasTrackPosition)
            {
                Vector3 ShipToCamera = TrackPosition - WatchedShip.Position;
                float AheadDistance = Vector3.Dot(ShipToCamera, WatchedShip.Rotation.Forward);
                IsShipPast = AheadDistance < -TrackMoveOnDistance * 0.15f || ShipToCamera.Length() > TrackMoveOnDistance;
            }

            if (!HasTrackPosition || IsShipPast || TrackShipIndex != Run.WatchedShipIndex)
            {
                Vector3 AheadPosition = Run.GetWatchedPositionAhead(TrackAheadTime);
                TrackPosition = AheadPosition + WatchedShip.Rotation.Right * TrackSideDistance + WatchedShip.Rotation.Down * TrackHeight;
                HasTrackPosition = true;
                TrackShipIndex = Run.WatchedShipIndex;
            }

            CameraPosition3D = TrackPosition;
            Vector3 TargetPosition = WatchedShip.Position + WatchedShip.Rotation.Down * 2f;

            View = Matrix.CreateLookAt(CameraPosition3D, TargetPosition, Vector3.Down);
        }

        /// <summary>
        /// The free camera starts where the camera was, looking where it looked.
        /// </summary>
        private void StartFreeFlight()
        {
            Vector3 ViewForward = Matrix.Invert(View).Forward;
            FreeYaw = (float)Math.Atan2(ViewForward.X, -ViewForward.Z);
            FreePitch = (float)Math.Asin(MathHelper.Clamp(-ViewForward.Y, -1f, 1f));
        }

        private void UpdateFree(float DeltaTime)
        {
            KeyboardState CurrentKeyboard = Keyboard.GetState();
            GamePadState CurrentPad = GamePad.GetState(PlayerIndex.One);

            float Yaw = CurrentPad.ThumbSticks.Right.X;
            float Pitch = CurrentPad.ThumbSticks.Right.Y;
            if (CurrentKeyboard.IsKeyDown(Keys.F))
            {
                Yaw -= 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.H))
            {
                Yaw += 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.T))
            {
                Pitch += 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.G))
            {
                Pitch -= 1f;
            }

            FreeYaw += Yaw * FreeLookSpeed * DeltaTime;
            FreePitch = MathHelper.Clamp(FreePitch + Pitch * FreeLookSpeed * DeltaTime, -MaxFreePitch, MaxFreePitch);

            Vector3 Forward = new Vector3((float)(Math.Sin(FreeYaw) * Math.Cos(FreePitch)), (float)-Math.Sin(FreePitch), (float)(-Math.Cos(FreeYaw) * Math.Cos(FreePitch)));
            Vector3 RightDirection = Vector3.Normalize(Vector3.Cross(Forward, Vector3.Down));

            float MoveForward = CurrentPad.ThumbSticks.Left.Y;
            float MoveRight = CurrentPad.ThumbSticks.Left.X;
            float MoveUp = CurrentPad.Triggers.Right - CurrentPad.Triggers.Left;
            if (CurrentKeyboard.IsKeyDown(Keys.I))
            {
                MoveForward += 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.K))
            {
                MoveForward -= 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.L))
            {
                MoveRight += 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.J))
            {
                MoveRight -= 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.O))
            {
                MoveUp += 1f;
            }

            if (CurrentKeyboard.IsKeyDown(Keys.U))
            {
                MoveUp -= 1f;
            }

            float Speed = FreeMoveSpeed;
            if (CurrentKeyboard.IsKeyDown(Keys.LeftShift) || CurrentPad.Buttons.LeftStick == ButtonState.Pressed)
            {
                Speed *= FreeFastMultiplier;
            }

            CameraPosition3D += (Forward * MoveForward + RightDirection * MoveRight + Vector3.Down * MoveUp) * Speed * DeltaTime;

            View = Matrix.CreateLookAt(CameraPosition3D, CameraPosition3D + Forward, Vector3.Down);
        }
    }
}
