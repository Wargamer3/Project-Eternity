using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character the player puts behind a wall with a key, outside of a fight: it goes to it, leans its back on it, moves along it, and looks past its end or over its top.
    public sealed class CoverMoves
    {
        public enum Looks { None, Left, Right, Over }

        // How far a wall can be, the way the character goes and on its other sides.
        private const float LongestWayAhead = 2.4f * PracticeMath.UnitsPerMeter;
        private const float LongestWayAround = 1.1f * PracticeMath.UnitsPerMeter;
        // It turns its back to the wall this close to it: a blade held ahead doesn't go through it.
        private const float BesideDistance = PhysicsManager.CharacterRadius + .3f * PracticeMath.UnitsPerMeter;
        private const float CornerDistance = PhysicsManager.CharacterRadius + .16f * PracticeMath.UnitsPerMeter;
        private const float FastestPull = 1.1f * PracticeMath.UnitsPerMeter;
        private const float KeptDistance = PhysicsManager.CharacterRadius + PhysicsManager.CharacterMargin * .5f;
        // The shoulder is just hidden with the end of the wall this far from the middle of the body, as its clips have it.
        private const float EndRoom = .32f * PracticeMath.UnitsPerMeter;
        private const float NearEnd = .05f * PracticeMath.UnitsPerMeter;
        // Its eyes clear the top of a wall this high.
        private const float HighestLookedOver = 1.5f * PracticeMath.UnitsPerMeter;
        // How long the player steers away from the wall before the character leaves it, and to another wall that meets it before it takes that one.
        private const float LeaveSeconds = .18f;
        private const float CornerSeconds = .12f;
        private const float LongestApproachSeconds = 1.8f;
        // It is lost when the character can't find its face anymore for this long.
        private const float LostSeconds = .2f;
        // The share of the wish that counts as going along the wall, or away from it.
        private const float WishShare = .6f;
        private const float WalkPace = 1.35f;
        private const float RunPace = 1.9f;
        private const float TurnRate = 8f;
        private const float PullRate = 6f;

        private readonly PlayerCharacter Character;
        // Null when it isn't in cover.
        private CoverWall Wall;
        private bool IsApproaching;
        private float ApproachSeconds;
        private float SecondsAway;
        private float SecondsInCorner;
        private float SecondsLost;

        // Where the character looks past the wall.
        public Looks Look { get; private set; }
        // Which way it goes along the wall: 1 to its left, -1 to its right, and 0 when it waits.
        public int WalkingSide { get; private set; }
        // It crouches even where the wall is taller.
        public bool StaysLow { get; private set; }

        public CoverMoves(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool IsTaken()
        {
            return Wall != null;
        }

        // Its back is on the wall, or goes to it.
        public bool IsBesideWall()
        {
            return Wall != null && !IsApproaching;
        }

        public CoverWall GetWall()
        {
            return Wall;
        }

        // Takes the wall the player steers to, or the nearest one. False when there is none.
        public bool Take(Vector3 WantedDirection)
        {
            CoverWall FoundWall = CoverWall.Look(Character, WantedDirection, LongestWayAhead);
            if (FoundWall == null)
            {
                FoundWall = CoverWall.FindNearest(Character, LongestWayAround);
            }

            if (FoundWall == null)
            {
                return false;
            }

            Wall = FoundWall;
            IsApproaching = true;
            ApproachSeconds = 0f;
            SecondsAway = 0f;
            SecondsInCorner = 0f;
            SecondsLost = 0f;
            Look = Looks.None;
            WalkingSide = 0;
            return true;
        }

        public void Leave()
        {
            Wall = null;
            IsApproaching = false;
            Look = Looks.None;
            WalkingSide = 0;
        }

        // Moves the character for the player this frame. It may have left its cover after it.
        public void Advance(GroundMoveWish Wish, float Seconds)
        {
            StaysLow = Wish.Crouches;
            CoverWall SeenWall = CoverWall.Look(Character, -Wall.Normal, LongestWayAhead);
            if (SeenWall == null)
            {
                SecondsLost += Seconds;
                if (SecondsLost > LostSeconds)
                {
                    Leave();
                }

                return;
            }

            SecondsLost = 0f;
            Wall = SeenWall;
            bool IsLow = StaysLow || (!IsApproaching && GetHiddenHeight() < CoverPosture.CrouchedBelow);
            Character.Movement.CurrentPose = Pose.Stand;
            if (IsLow || !HasRoomToStand())
            {
                Character.Movement.CurrentPose = Pose.Crouch;
            }

            if (IsApproaching)
            {
                Approach(Wish, Seconds);
                return;
            }

            FollowWish(Wish, Seconds);
            if (Wall != null)
            {
                MoveBody(Wish);
                ActionStep.Turn(Character, Wall.GetBackYaw(), TurnRate, Seconds);
            }
        }

        // How high what hides it is, as high as it lets its body be.
        public float GetHiddenHeight()
        {
            if (StaysLow)
            {
                return Math.Min(Wall.Height, CoverPosture.Low.HiddenHeight);
            }

            return Wall.Height;
        }

        // From where it stands to where the camera looks, on the map and up: past the end of the wall, or over its top.
        public Vector3 GetViewShift()
        {
            if (Wall == null)
            {
                return Vector3.Zero;
            }

            switch (Look)
            {
                case Looks.Left:
                    return Wall.GetLeft() * (.6f * PracticeMath.UnitsPerMeter);

                case Looks.Right:
                    return -Wall.GetLeft() * (.6f * PracticeMath.UnitsPerMeter);

                case Looks.Over:
                    return new Vector3(0f, 0f, .35f * PracticeMath.UnitsPerMeter);

                default:
                    return Vector3.Zero;
            }
        }

        private void Approach(GroundMoveWish Wish, float Seconds)
        {
            ApproachSeconds += Seconds;
            if (ApproachSeconds > LongestApproachSeconds)
            {
                Leave();
                return;
            }

            if (Wall.Distance <= BesideDistance)
            {
                IsApproaching = false;
                return;
            }

            double Strength = GroundLocomotion.WalkStrength;
            if (Wish.Runs || Wall.Distance > LongestWayAround)
            {
                Strength = GroundLocomotion.RunStrength;
            }

            Character.Movement.Move(-Wall.Normal, Strength, Seconds);
        }

        private void FollowWish(GroundMoveWish Wish, float Seconds)
        {
            Look = Looks.None;
            WalkingSide = 0;
            float Along = Vector3.Dot(Wish.Direction, Wall.GetLeft());
            float Away = Vector3.Dot(Wish.Direction, Wall.Normal);
            if (Away > WishShare)
            {
                SecondsAway += Seconds;
                if (SecondsAway > LeaveSeconds)
                {
                    Leave();
                }

                return;
            }

            SecondsAway = 0f;
            if (Math.Abs(Along) > WishShare)
            {
                GoAlong(Math.Sign(Along), Seconds);
                return;
            }

            SecondsInCorner = 0f;
            if (Away < -WishShare && Wall.Height <= HighestLookedOver)
            {
                Look = Looks.Over;
            }
        }

        // Along the wall until its end, which it looks past, or until another one that meets it.
        private void GoAlong(int Side, float Seconds)
        {
            Vector3 SideDirection = Wall.GetLeft() * Side;
            float Room = Wall.RightRoom;
            if (Side > 0)
            {
                Room = Wall.LeftRoom;
            }

            CoverWall MeetingWall = CoverWall.Look(Character, SideDirection, CornerDistance);
            if (MeetingWall != null && Vector3.Dot(MeetingWall.Normal, SideDirection) < -WishShare)
            {
                SecondsInCorner += Seconds;
                if (SecondsInCorner > CornerSeconds)
                {
                    SecondsInCorner = 0f;
                    Wall = MeetingWall;
                }

                return;
            }

            SecondsInCorner = 0f;
            if (Room > EndRoom + NearEnd)
            {
                WalkingSide = Side;
            }
            else if (Side > 0)
            {
                Look = Looks.Left;
            }
            else
            {
                Look = Looks.Right;
            }
        }

        // Against the wall, at the pace of the posture it is in.
        private void MoveBody(GroundMoveWish Wish)
        {
            float Pace = WalkPace;
            if (Wish.Runs)
            {
                Pace = RunPace;
            }

            Vector3 Velocity = Wall.GetLeft() * (WalkingSide * Pace * Character.Animation.Cover.GetStrideUnits());
            if (Look == Looks.Left)
            {
                Velocity = Wall.GetLeft() * GetPull(Wall.LeftRoom - EndRoom);
            }
            else if (Look == Looks.Right)
            {
                Velocity = -Wall.GetLeft() * GetPull(Wall.RightRoom - EndRoom);
            }

            Velocity -= Wall.Normal * GetPull(Wall.Distance - KeptDistance);
            float Speed = Velocity.Length();
            if (Speed < .01f)
            {
                ActionStep.Dash(Character, Wall.Normal, 0f, 0d);
                return;
            }

            ActionStep.Dash(Character, Velocity / Speed, Speed / PracticeMath.UnitsPerMeter, 0d);
            Noise.Stamp(Character, Speed);
        }

        // How fast the body goes to a place this far from it, in units per second.
        private static float GetPull(float Distance)
        {
            return MathHelper.Clamp(Distance * PullRate, -FastestPull, FastestPull);
        }

        private bool HasRoomToStand()
        {
            return Character.Movement.Physics == null || Character.Movement.Physics.HasRoomFor(Character, Pose.Stand);
        }
    }
}
