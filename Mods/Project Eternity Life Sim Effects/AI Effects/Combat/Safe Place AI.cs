using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where a creature can run to: out of an area, or away from a hostile, with nothing in the way.
    /// </summary>
    public static class SafePlaceAI
    {
        private const int WayCount = 16;
        private const float StepUnits = 12f;
        private const float MarginUnits = 14f;
        private const float LongestExitFeet = 40f;
        // How far a way can turn from straight away from the hostile, on each side, and in how many steps.
        private const int TurnCount = 4;
        private const float TurnDegrees = 25f;

        /// <summary>The closest place out of the area. False when there is none it could run to.</summary>
        public static bool FindExit(PlayerCharacter Runner, SpellDamageArea Area, out Vector3 Exit)
        {
            Exit = Runner.Position;
            SpellDamageArea FramedArea = Area.InFrame(CombatFrame.FrameOf(Runner));
            float LargerSpaceUnits = SpellDamageArea.GetLargerSpaceUnits(Runner);
            float ShortestWay = PracticeMath.ToUnits(LongestExitFeet);
            for (int W = 0; W < WayCount; W++)
            {
                Vector3 Way = GetWay(W * MathHelper.TwoPi / WayCount);
                float Length = StepUnits;
                while (Length < ShortestWay && FramedArea.ContainsSpaceAt(Runner.Position + Way * Length, LargerSpaceUnits))
                {
                    Length += StepUnits;
                }

                Vector3 Place = Runner.Position + Way * (Length + MarginUnits);
                if (Length < ShortestWay && IsOpen(Runner, Place))
                {
                    ShortestWay = Length;
                    Exit = Place;
                }
            }

            return ShortestWay < PracticeMath.ToUnits(LongestExitFeet);
        }

        /// <summary>A place farther from the hostile, as straight away from it as the walls and the furniture allow.</summary>
        public static bool FindPlaceAway(PlayerCharacter Runner, PlayerCharacter Hostile, float Distance, out Vector3 Place)
        {
            Vector3 Away = Runner.Position - CombatFrame.PositionSeenBy(Runner, Hostile);
            float Angle = MathF.Atan2(Away.Y, Away.X);
            Place = Runner.Position + GetWay(Angle) * Distance;
            if (IsOpen(Runner, Place))
            {
                return true;
            }

            for (int T = 1; T <= TurnCount; T++)
            {
                foreach (float Side in new float[] { -1f, 1f })
                {
                    Place = Runner.Position + GetWay(Angle + Side * T * MathHelper.ToRadians(TurnDegrees)) * Distance;
                    if (IsOpen(Runner, Place))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Vector3 GetWay(float Angle)
        {
            return new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f);
        }

        /// <summary>True when nothing stands on the way to the place, nor on it.</summary>
        public static bool IsOpen(PlayerCharacter Runner, Vector3 Place)
        {
            return RangedCover.IsWayOpen(Runner, Place) && !WorldStream.DungeonPlaces.IsFurnished(CombatFrame.FrameOf(Runner), Place);
        }
    }
}
