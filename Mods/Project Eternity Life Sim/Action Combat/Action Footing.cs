using System;
using System.Numerics;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground one foot of a striking body stands on, as the step of a stair in front of it. The clips are made for a flat ground.
    public sealed class ActionFooting
    {
        // The highest step a foot climbs in a blow, and how far below the body it reaches. Against a higher one, the foot stays closer to the body.
        public const float HighestRise = .45f * PracticeMath.UnitsPerMeter;
        private const float LowestRise = -.25f * PracticeMath.UnitsPerMeter;
        private const int CloserPlaceCount = 4;
        private const float RiseRate = 22f;
        // From the base of the toes to their tip.
        public const float ToeLength = .1f * PracticeMath.UnitsPerMeter;

        private readonly PlayerCharacter Character;
        private bool IsKnown;
        // How high the ground under the foot is above the one under the body.
        private float Rise;

        public ActionFooting(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public void Forget()
        {
            IsKnown = false;
        }

        // From where the toes would be on a flat ground to where the real one has them. IsLifted: the foot is in the air, and only has to pass over the ground.
        // BodyPoint: the ground under the middle of the body.
        public Vector3 GetOffset(Vector3 ToePoint, Vector3 Hip, bool IsLifted, Vector3 BodyPoint, Xna.Vector3 Shift, float Seconds)
        {
            float BodyHeight = BodyPoint.Y;
            float ToeHeight = 0f;
            if (IsLifted)
            {
                ToeHeight = Math.Max(0f, ToePoint.Y - BodyHeight);
            }

            Vector3 Offset = GetWallOffset(ToePoint, ToeHeight, BodyPoint);
            Offset += GetStepBack(ToePoint + Offset, Hip, HighestRise + ToeHeight, BodyHeight, Shift);
            float WantedRise = Math.Clamp(GetGroundRise(ToePoint + Offset, BodyHeight, Shift), LowestRise, HighestRise + ToeHeight);
            if (IsLifted)
            {
                WantedRise = Math.Max(0f, WantedRise - ToeHeight);
            }

            Rise += (WantedRise - Rise) * (1f - MathF.Exp(-Seconds * RiseRate));
            if (!IsKnown)
            {
                IsKnown = true;
                Rise = WantedRise;
            }

            Offset.Y = Rise;
            return Offset;
        }

        // A wall between the middle of the body and the foot keeps the foot on its side. One raised above the wall, as in a kick, passes over it.
        private Vector3 GetWallOffset(Vector3 ToePoint, float ToeHeight, Vector3 BodyPoint)
        {
            PhysicsManager Physics = Character.Movement.Physics;
            Vector3 FromBody = ToePoint - BodyPoint;
            FromBody.Y = 0f;
            float Length = FromBody.Length();
            if (Physics == null || Length < .01f || ToeHeight > HighestRise)
            {
                return Vector3.Zero;
            }

            Vector3 Direction = FromBody / Length;
            float FootTip = Length + ToeLength;
            float Room = Physics.GetRoomAhead(Character, new Xna.Vector3(Direction.X, Direction.Z, 0f), HighestRise, FootTip);
            return Direction * (Room - FootTip);
        }

        private float GetGroundRise(Vector3 Point, float BodyHeight, Xna.Vector3 Shift)
        {
            return FootPlant.GetFootGround(Character, Point.X - Shift.X, Point.Z - Shift.Z).Height + Shift.Y - BodyHeight;
        }

        // To where a step too high for the foot lets it stand, closer to under the hip.
        private Vector3 GetStepBack(Vector3 Point, Vector3 Hip, float LongestRise, float BodyHeight, Xna.Vector3 Shift)
        {
            Vector3 ToHip = Hip - Point;
            ToHip.Y = 0f;
            for (int P = 0; P < CloserPlaceCount; P++)
            {
                Vector3 StepBack = ToHip * P / CloserPlaceCount;
                if (GetGroundRise(Point + StepBack, BodyHeight, Shift) <= LongestRise)
                {
                    return StepBack;
                }
            }

            return ToHip;
        }
    }
}
