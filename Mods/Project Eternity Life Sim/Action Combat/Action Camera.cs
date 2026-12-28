using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The view of an action fight: behind the character, turned by the mouse or the pad, and to the locked foe.
    public sealed class ActionCamera
    {
        private const float StartingPitchDegrees = 20f;
        private const float StartingDistance = 125f;
        private const float NearestDistance = 60f;
        private const float FarthestDistance = 200f;
        // The view stands this far to the side of the character, and turns this far from the line to the locked foe, so that the character doesn't hide it.
        private const float ShoulderMeters = .35f;
        private const float LockDegrees = 13f;
        // What the camera looks at, above the feet: high enough to see the foe over the shoulders.
        private const float FocusMeters = 1.25f;
        private const float FollowRate = 14f;
        private const float LockRate = 4f;
        private const float PadRadiansPerSecond = 3f;
        private const float WallMargin = 4f;
        // A camera on the very point it looks at would look nowhere.
        private const float SmallestBoom = 1f;
        // A dungeon hides the walls between the view and what it looks at (DungeonCutaway). With less than this share of its distance behind the character, the view goes through them,
        // high enough to look over what stands along them.
        private const float RoomShare = .7f;
        private const float ThroughWallPitchDegrees = 42f;
        private const float LengthenRate = 8f;
        // With something else behind the character, the view rises above it by steps until it has this share of its distance, or up to the last step.
        private const float FreeShare = .45f;
        private const float RaiseStepDegrees = 12f;
        private const float HighestPitchDegrees = 80f;
        private const float RaiseRate = 6f;
        // In front of a foe larger than a person, the view goes back and up, to show the whole of it.
        private const float DistanceShareBySize = .35f;
        private const float FocusMetersBySize = .45f;
        private const float LargestSizeShare = 4f;
        private const float SizeFollowRate = 2f;
        private const float WatchedMeters = 12f;
        // How far a blow shakes the view.
        private const float ShockLength = 2.4f;
        private const float ShockSideRate = 61f;
        private const float ShockHeightRate = 47f;

        private readonly NavMapGameManager MapManager;
        private PlayerCharacter Character;
        private readonly ThirdPersonRig Rig;
        public readonly Camera3D Camera;
        // What the player looked through before the fight, and how.
        public Camera3D CameraBeforeFight;
        public readonly CameraStyle ViewBeforeFight;
        private float Distance;
        // How much higher than the player asks the view is, in radians.
        private float RaisedPitch;
        // How far from what it looks at the view is now.
        private float BoomLength;
        // How much larger than a person the foe it shows is: 0 for one of the same size.
        private float AddedSize;
        private float ShakenSeconds;
        // Whether it already looks at the character.
        private bool HasFocus;
        // Whether the mouse was held at the middle of the window last frame.
        private bool MouseCaptured;

        public ActionCamera(NavMapGameManager MapManager, PlayerCharacter Character, Camera3D CameraBeforeFight, CameraStyle ViewBeforeFight)
        {
            this.CameraBeforeFight = CameraBeforeFight;
            this.ViewBeforeFight = ViewBeforeFight;
            this.MapManager = MapManager;
            this.Character = Character;
            Camera = new DefaultCamera(GameScreen.GraphicsDevice);
            Rig = new ThirdPersonRig();
            Rig.Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            Rig.Pitch = MathHelper.ToRadians(StartingPitchDegrees);
            Distance = StartingDistance;
            BoomLength = StartingDistance;
        }

        // The view goes over to another character, and keeps looking the same way.
        public void Follow(PlayerCharacter NextCharacter)
        {
            Character = NextCharacter;
        }

        public float GetYaw()
        {
            return Rig.Yaw;
        }

        public void Turn(Vector2 PadLook, double Seconds)
        {
            Vector2 PadTurn = PadLook * PadRadiansPerSecond * Convert.ToSingle(Seconds) / ThirdPersonRig.MouseSensitivity;
            Rig.Orbit(PadTurn.X, -PadTurn.Y);
            TurnWithMouse();
            int ScrollValue = MouseHelper.InputMouseWheelValue();
            Distance = MathHelper.Clamp(Distance - ScrollValue / 120f * ThirdPersonRig.ZoomSensitivity * 2f, NearestDistance, FarthestDistance);
        }

        // The mouse always turns the view, held at the middle of the window.
        private void TurnWithMouse()
        {
            if (!MouseHelper.WindowActive)
            {
                MouseCaptured = false;
                return;
            }

            int CenterX = GameScreen.GraphicsDevice.PresentationParameters.BackBufferWidth / 2;
            int CenterY = GameScreen.GraphicsDevice.PresentationParameters.BackBufferHeight / 2;
            MouseState Pointer = Mouse.GetState();

            // The first captured frame only brings the pointer to the middle, so where it was does not turn the view.
            if (MouseCaptured)
            {
                Rig.Orbit(Pointer.X - CenterX, Pointer.Y - CenterY);
            }

            Mouse.SetPosition(CenterX, CenterY);
            MouseCaptured = true;
        }

        public void ReleaseMouse()
        {
            MouseCaptured = false;
        }

        // The view shakes with the shock of a blow, from 0 to 1, once it is where it goes.
        public void Shake(float Shock, double Seconds)
        {
            ShakenSeconds += Convert.ToSingle(Seconds);
            Vector3 Side = new Vector3(-MathF.Cos(Rig.Yaw), 0f, MathF.Sin(Rig.Yaw)) * MathF.Sin(ShakenSeconds * ShockSideRate);
            Vector3 Offset = (Side + Vector3.Up * MathF.Cos(ShakenSeconds * ShockHeightRate)) * (Shock * ShockLength);
            Camera.CameraPosition3D += Offset;
            WorldAnchor.Look(Camera);
            Camera.CameraRotation = Camera.View;
        }

        private float GetAddedSize()
        {
            float LargestSize = 1f;
            foreach (PlayerCharacter StandingFoe in Character.Combat.CombatEncounter.Action.GetStandingFoes(Character))
            {
                if (ActionArc.GetDistance(Character, StandingFoe) <= WatchedMeters * PracticeMath.UnitsPerMeter)
                {
                    LargestSize = Math.Max(LargestSize, 1f / ActionStep.GetQuicknessShare(StandingFoe));
                }
            }

            return Math.Min(LargestSize, LargestSizeShare) - 1f;
        }

        // LockedTarget: the foe the view turns to. Null without one.
        public void Update(PlayerCharacter LockedTarget, double Seconds)
        {
            if (Character.Combat.CombatEncounter != null)
            {
                AddedSize = MathHelper.Lerp(AddedSize, GetAddedSize(), 1f - MathF.Exp(-SizeFollowRate * Convert.ToSingle(Seconds)));
            }

            if (LockedTarget != null)
            {
                float Turn = MathHelper.WrapAngle(ActionArc.GetYawTo(Character, LockedTarget) - Rig.Yaw);
                float FreeTurn = MathHelper.ToRadians(LockDegrees);
                Turn -= MathHelper.Clamp(Turn, -FreeTurn, FreeTurn);
                Rig.Yaw = MathHelper.WrapAngle(Rig.Yaw + Turn * (1f - MathF.Exp(-LockRate * Convert.ToSingle(Seconds))));
            }

            Vector3 Feet = new Vector3(Character.Position.X, Character.Position.Z, Character.Position.Y);
            Vector3 Shoulder = new Vector3(-MathF.Cos(Rig.Yaw), 0f, MathF.Sin(Rig.Yaw)) * (ShoulderMeters * PracticeMath.UnitsPerMeter);
            Vector3 Chest = ChunkOrigin.Camera(CombatFrame.FrameOf(Character), Feet) + Vector3.Up * ((FocusMeters + AddedSize * FocusMetersBySize) * PracticeMath.UnitsPerMeter);
            Vector3 Focus = Chest + Vector3.Normalize(Shoulder) * GetFreeLength(Chest, Chest + Shoulder, false);
            if (!HasFocus)
            {
                HasFocus = true;
                Camera.LookAtTarget = Focus;
            }
            else
            {
                Camera.LookAtTarget = Vector3.Lerp(Camera.LookAtTarget, Focus, 1f - MathF.Exp(-FollowRate * Convert.ToSingle(Seconds)));
            }

            bool GoesThroughWalls = IsInDungeon() && GetFreeBoom(0f, false) < GetWantedLength() * RoomShare;
            RaisedPitch = MathHelper.Lerp(RaisedPitch, GetWantedRaise(GoesThroughWalls), 1f - MathF.Exp(-RaiseRate * Convert.ToSingle(Seconds)));
            float FreeLength = GetFreeBoom(RaisedPitch, GoesThroughWalls);
            // It comes closer at once, and goes back smoothly.
            BoomLength = Math.Min(FreeLength, MathHelper.Lerp(BoomLength, FreeLength, 1f - MathF.Exp(-LengthenRate * Convert.ToSingle(Seconds))));
            Camera.CameraPosition3D = Camera.LookAtTarget + Rig.Offset(Rig.Pitch + RaisedPitch, BoomLength);
            WorldAnchor.Look(Camera);
            Camera.CameraRotation = Camera.View;
        }

        private bool IsInDungeon()
        {
            return WorldStream.DungeonPlaces.GetHallsOf(Character) != null;
        }

        // How far the view can go back from what it looks at, that much higher than the player asks.
        private float GetFreeBoom(float Raise, bool GoesThroughWalls)
        {
            return GetFreeLength(Camera.LookAtTarget, Camera.LookAtTarget + Rig.Offset(Rig.Pitch + Raise, GetWantedLength()), GoesThroughWalls);
        }

        private float GetWantedLength()
        {
            return Distance * (1f + AddedSize * DistanceShareBySize);
        }

        // The smallest raise that leaves the view enough room, or else the one that leaves it the most.
        private float GetWantedRaise(bool GoesThroughWalls)
        {
            float FirstRaise = 0f;
            if (GoesThroughWalls)
            {
                FirstRaise = Math.Max(0f, MathHelper.ToRadians(ThroughWallPitchDegrees) - Rig.Pitch);
            }

            float BestRaise = FirstRaise;
            float LongestBoom = 0f;
            for (float Raise = FirstRaise; Rig.Pitch + Raise <= MathHelper.ToRadians(HighestPitchDegrees); Raise += MathHelper.ToRadians(RaiseStepDegrees))
            {
                float FreeBoom = GetFreeBoom(Raise, GoesThroughWalls);
                if (FreeBoom >= GetWantedLength() * FreeShare)
                {
                    return Raise;
                }

                if (FreeBoom > LongestBoom)
                {
                    LongestBoom = FreeBoom;
                    BestRaise = Raise;
                }
            }

            return BestRaise;
        }

        // How far one can go toward the wanted position and stay on this side of what is in the way.
        private float GetFreeLength(Vector3 LookTarget, Vector3 WantedPosition, bool GoesThroughWalls)
        {
            Vector3 Boom = WantedPosition - LookTarget;
            float WantedLength = Boom.Length();
            Vector3 Direction = Boom / WantedLength;
            ChunkSurfaceHit BoomHit;
            bool IsBlocked;
            if (IsInDungeon())
            {
                IsBlocked = ChunkSolidQuery.TryRay(MapManager.UpdatedMaps, new Ray(LookTarget, Direction), WantedLength + WallMargin, int.MaxValue, out BoomHit);
            }
            else
            {
                IsBlocked = ChunkSurfaceQuery.TryRay(MapManager.UpdatedMaps, new Ray(LookTarget, Direction), WantedLength + WallMargin, out BoomHit);
            }

            if (!IsBlocked || (GoesThroughWalls && IsHiddenFromView(BoomHit.Building)))
            {
                return WantedLength;
            }

            return Math.Max(BoomHit.Distance - WallMargin, SmallestBoom);
        }

        // True for what a dungeon doesn't draw between the view and what it looks at.
        private static bool IsHiddenFromView(BuildingItem Stone)
        {
            return Stone != null && (DungeonMasonry.IsHallWall(Stone) || DungeonMasonry.IsPillar(Stone) || DungeonMasonry.IsCeiling(Stone));
        }
    }
}
