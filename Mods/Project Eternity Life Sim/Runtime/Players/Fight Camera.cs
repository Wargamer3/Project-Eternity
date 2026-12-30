using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The life camera above a turn-based fight. It follows the watched fighter and turns and zooms with the mouse every frame, under every encounter menu.
    public class FightCamera
    {
        private const float StartingDistance = 140f;
        private const float MinimumDistance = 40f;
        private const float MaximumDistance = 500f;
        private const float ZoomPerWheelStep = 0.85f;
        // How fast the view glides to the next combatant, per second.
        private const float FollowRate = 6f;
        // How far the view pans per second, as a share of its distance to the ground.
        private const float PanRate = 1.2f;
        // Ground covered per screen pixel at a distance of one, for the 45 degree field of view: 2 tan(22.5) over the height.
        private const float GroundPerPixelAtUnitDistance = 0.83f;

        public readonly LifeSimFreeCamera Camera;
        public readonly Camera3D CameraBeforeFight;
        private Vector3 Focus;
        private bool HasFocus;
        // Where the player moved the view from the fighter, back to nothing when another fighter takes the turn.
        private Vector3 PanOffset;
        private PlayerCharacter LastWatchedFighter;

        public FightCamera(GraphicsDevice Device, PlayerOverseer Owner, Camera3D CameraBeforeFight)
        {
            this.CameraBeforeFight = CameraBeforeFight;
            Camera = new LifeSimFreeCamera(Device, Owner);
            Camera.Distance = StartingDistance;
        }

        // Pan is the held direction on the ground, X to the right and Y forward from the view.
        // Drag is how far the mouse grabbed the ground this frame, in pixels of a view PaneHeight tall. Zoom is how far the mouse wheel turned over that view.
        public void Update(PlayerCharacter WatchedFighter, float Seconds, Vector2 Pan, Vector2 Drag, int Zoom, int PaneHeight)
        {
            if (WatchedFighter != LastWatchedFighter)
            {
                LastWatchedFighter = WatchedFighter;
                PanOffset = Vector3.Zero;
            }

            if (Pan != Vector2.Zero)
            {
                PanOffset += LifeSimFreeCamera.GroundDirection(new Vector2(Pan.X, -Pan.Y), Camera.Yaw) * Camera.Distance * PanRate * Seconds;
            }

            if (Drag != Vector2.Zero && PaneHeight > 0)
            {
                float GroundPerPixel = GroundPerPixelAtUnitDistance * Camera.Distance / PaneHeight;
                PanOffset += LifeSimFreeCamera.GroundDirection(new Vector2(-Drag.X, -Drag.Y), Camera.Yaw) * GroundPerPixel;
            }

            if (MouseHelper.InputRightButtonHold())
            {
                float MouseX = MouseHelper.MouseStateCurrent.X - MouseHelper.MouseStateLast.X;
                float MouseY = MouseHelper.MouseStateCurrent.Y - MouseHelper.MouseStateLast.Y;
                Camera.Orbit(MouseX, MouseY);
            }

            if (Zoom != 0)
            {
                float DistanceScale = (float)Math.Pow(ZoomPerWheelStep, Zoom / 120f);
                Camera.Distance = MathHelper.Clamp(Camera.Distance * DistanceScale, MinimumDistance, MaximumDistance);
            }

            if (WatchedFighter == null || WatchedFighter.SharedMapContex == null)
            {
                Camera.Aim(Camera.LookAtTarget);
                return;
            }

            Vector3 WatchedPosition = WatchedFighter.Position;
            MapInfo WatchedFrame = WatchedFighter.SharedMapContex.CurrentMapInfo;
            SpellViewpoint LookedViewpoint = WatchedFighter.ActiveSpells.GetLookedThroughViewpoint();
            if (LookedViewpoint != null)
            {
                WatchedPosition = LookedViewpoint.GetPosition();
                WatchedFrame = LookedViewpoint.GetFrame();
            }

            Vector3 Target = ChunkOrigin.Camera(WatchedFrame, new Vector3(WatchedPosition.X, WatchedPosition.Z, WatchedPosition.Y));
            Target.Y += 0.85f * PracticeMath.UnitsPerMeter;
            Target += PanOffset;
            if (HasFocus)
            {
                Focus = Vector3.Lerp(Focus, Target, 1f - (float)Math.Exp(-FollowRate * Seconds));
            }
            else
            {
                Focus = Target;
                HasFocus = true;
            }
            Camera.Aim(Focus);
        }
    }
}
