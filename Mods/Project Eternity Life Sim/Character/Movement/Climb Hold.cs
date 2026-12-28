using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a body on a wall holds with its hands, and where it is then. It hangs from one edge when both hands are as high, and is spread on the wall when one is higher.
    public sealed class ClimbHold
    {
        // How far from the wall the feet of a body that holds it are, in meters of the body its clips are authored on.
        public const float WallWay = .25f;
        private const float LevelHands = .1f;
        // Where its chest is under its hands, and how much farther out than them the wall can come there.
        private const float ChestSide = .12f;
        private const float ChestHeight = 1.05f;
        private const float ChestRoom = .1f;
        private const float LongestBulge = .16f;
        // Where the feet of a body that hangs are on the wall, and how far from them it can be.
        private const float FootSide = .2f;
        private const float FootHeight = .25f;
        private const float DeepestFoothold = .5f;

        public readonly WallRelief Relief;
        public readonly WallGrip LeftGrip;
        public readonly WallGrip RightGrip;
        // The wall goes on under what it holds: its feet are on it.
        public readonly bool HasFootholds;
        // Between its feet, as it is drawn, on the map.
        public Vector3 Place { get; private set; }

        // Meter: how much of the world a meter of the clips is for that body. HangingReach and SpreadReach: how high above its feet the edges are, in these meters.
        // OverRise: how much higher it hangs with its fingers over the edge than with only their tips on it.
        public ClimbHold(WallRelief Relief, WallGrip LeftGrip, WallGrip RightGrip, float Meter, float HangingReach, float SpreadReach, float OverRise)
        {
            this.Relief = Relief;
            this.LeftGrip = LeftGrip;
            this.RightGrip = RightGrip;
            Vector3 Middle = (LeftGrip.Place + RightGrip.Place) * .5f;
            float GripOut = Math.Abs(Vector3.Dot(LeftGrip.Place - Middle, Relief.Normal));
            float Reach = SpreadReach;
            if (AreLevel(LeftGrip, RightGrip, Meter))
            {
                Reach = HangingReach - OverRise * Math.Min(LeftGrip.FingerRoom, RightGrip.FingerRoom);
            }

            // A wall that bulges under its hands keeps the body off it, as far as its arms let it.
            float HandZ = Math.Min(LeftGrip.Place.Z, RightGrip.Place.Z);
            float MiddleOut = Vector3.Dot(Middle - Relief.Place, Relief.Normal);
            float ChestOut = Relief.GetFarthest(Middle, ChestSide * Meter, HandZ - ChestHeight * Meter, HandZ) - MiddleOut;
            float Out = Math.Max(GripOut, Math.Min(ChestOut - ChestRoom * Meter, GripOut + LongestBulge * Meter));
            Place = Middle + Relief.Normal * (Out + WallWay * Meter) - Vector3.UnitZ * (Reach * Meter);
            HasFootholds = HasWallUnder(Meter);
        }

        public static bool AreLevel(WallGrip Grip, WallGrip OtherGrip, float Meter)
        {
            return Math.Abs(Grip.Place.Z - OtherGrip.Place.Z) <= LevelHands * Meter;
        }

        public bool IsHanging(float Meter)
        {
            return AreLevel(LeftGrip, RightGrip, Meter);
        }

        private bool HasWallUnder(float Meter)
        {
            Vector3 FootPlace = Place + Vector3.UnitZ * (FootHeight * Meter);
            Vector3 Aside = Relief.GetLeft() * (FootSide * Meter);
            return IsFoothold(FootPlace + Aside, Meter) && IsFoothold(FootPlace - Aside, Meter);
        }

        private bool IsFoothold(Vector3 FootPlace, float Meter)
        {
            float WallOut = Relief.GetDepth(FootPlace);
            float FootOut = Vector3.Dot(FootPlace - Relief.Place, Relief.Normal);
            return !float.IsNegativeInfinity(WallOut) && FootOut - WallOut <= DeepestFoothold * Meter;
        }

        // Between its hands.
        public Vector3 GetMiddle()
        {
            return (LeftGrip.Place + RightGrip.Place) * .5f;
        }

        public float GetYaw()
        {
            return MathF.Atan2(-Relief.Normal.X, -Relief.Normal.Y);
        }

        // Its relief is moved on its own: several holds share it.
        public void Rebase(Vector3 Offset)
        {
            Place += Offset;
            LeftGrip.Place += Offset;
            RightGrip.Place += Offset;
        }
    }
}
