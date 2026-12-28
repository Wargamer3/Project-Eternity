using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character stands on that is hardly wider than its feet, with a drop on both sides: a beam, the top of a wall or of a fence, the ridge of a roof. Its lengths are in units.
    public sealed class NarrowGround
    {
        // The ground lower than that under the feet doesn't hold them. A body that goes over a small post on it is higher.
        private const float LowestSupport = .16f * PracticeMath.UnitsPerMeter;
        private const float LowestStep = .32f * PracticeMath.UnitsPerMeter;
        // Where the ground is looked for all around, and how much of it holds the feet at the most.
        private const float LookRadius = .44f * PracticeMath.UnitsPerMeter;
        private const int Directions = 24;
        private const int RoughDirections = 8;
        private const int MostRoughSupport = 5;
        // One that goes on that way holds the feet in no more directions than these beside each other.
        private const int WidestWay = 7;
        // Its middle is measured across it at two places, the first ones of these where it is narrow: it isn't where another one meets it, where a post stands on it, nor past its end.
        private static readonly List<float> ListMeasuredWay = new List<float>
        {
            .28f * PracticeMath.UnitsPerMeter,
            .68f * PracticeMath.UnitsPerMeter,
            0f,
            .48f * PracticeMath.UnitsPerMeter,
            -.28f * PracticeMath.UnitsPerMeter,
            -.55f * PracticeMath.UnitsPerMeter
        };
        private const float Widest = .5f * PracticeMath.UnitsPerMeter;
        private const float SideSpacing = 1f;
        // Where along it the feet are, from the middle of the body, and how exactly it is as high as them.
        private static readonly List<float> ListFootWay = new List<float> { 0f, .25f * PracticeMath.UnitsPerMeter, -.25f * PracticeMath.UnitsPerMeter };
        private const float Level = .09f * PracticeMath.UnitsPerMeter;
        private const float SideReach = .72f * PracticeMath.UnitsPerMeter;
        // How far from the middle of the body its own can be, how much higher or lower than the feet, and how much it can go up or down.
        private const float FarthestMiddle = .52f * PracticeMath.UnitsPerMeter;
        private const float Unevenness = .16f * PracticeMath.UnitsPerMeter;
        private const float SteepestWay = .35f;
        // How low the ground is somewhere beside it, on both sides.
        private const float ShallowestDrop = .7f * PracticeMath.UnitsPerMeter;
        private const float SheerDrop = .4f * PracticeMath.UnitsPerMeter;
        private const float NearDrop = .12f * PracticeMath.UnitsPerMeter;
        private const float MiddleDrop = .35f * PracticeMath.UnitsPerMeter;
        private const float FarDrop = .75f * PracticeMath.UnitsPerMeter;

        // Along it, on the map, of unit length.
        public readonly Vector3 Axis;
        // From the character to its middle, across it.
        public readonly Vector3 Offset;
        // Its sides go straight down: a foot can't stand beside it.
        public readonly bool IsSheer;

        private NarrowGround(Vector3 Axis, Vector3 Offset, bool IsSheer)
        {
            this.Axis = Axis;
            this.Offset = Offset;
            this.IsSheer = IsSheer;
        }

        // Null when the ground under the character is wide, or low. WantedDirection: which way it goes, for the axis, and for the choice of one where several meet.
        public static NarrowGround Find(PlayerCharacter Character, Vector3 WantedDirection)
        {
            return Find(Character, WantedDirection, LowestSupport);
        }

        // The one it is already on. It can be over a post of it.
        public static NarrowGround Follow(PlayerCharacter Character, Vector3 Direction)
        {
            NarrowGround SeenGround = Find(Character, Direction, LowestSupport);
            if (SeenGround == null)
            {
                SeenGround = Find(Character, Direction, LowestStep);
            }

            return SeenGround;
        }

        private static NarrowGround Find(PlayerCharacter Character, Vector3 WantedDirection, float Lowest)
        {
            if (Character.Movement.Physics == null || IsWide(Character, Lowest))
            {
                return null;
            }

            Vector3 Way = FindWay(Character, WantedDirection, Lowest);
            if (Way == Vector3.Zero)
            {
                return null;
            }

            Vector3 Side = new Vector3(-Way.Y, Way.X, 0f);
            Vector3 FirstMiddle = Vector3.Zero;
            Vector3 SecondMiddle = Vector3.Zero;
            float HalfWidth = 0f;
            int Measured = 0;
            for (int W = 0; W < ListMeasuredWay.Count && Measured < 2; W++)
            {
                Vector3 Middle;
                float MeasuredHalfWidth;
                if (!GetMiddle(Character, Way * ListMeasuredWay[W], Side, Lowest, out Middle, out MeasuredHalfWidth))
                {
                    continue;
                }

                if (Measured == 0)
                {
                    FirstMiddle = Middle;
                    HalfWidth = MeasuredHalfWidth;
                }

                SecondMiddle = Middle;
                Measured++;
            }

            float Rise = GetDrop(Character, FirstMiddle) - GetDrop(Character, SecondMiddle);
            if (Measured < 2 || Math.Abs(Rise) > Unevenness + Vector3.Distance(FirstMiddle, SecondMiddle) * SteepestWay)
            {
                return null;
            }

            // From its nearest place to the other, whichever comes first along it.
            Vector3 Axis = Vector3.Normalize(SecondMiddle - FirstMiddle);
            Vector3 AcrossSide = new Vector3(-Axis.Y, Axis.X, 0f);
            if (!HasDrop(Character, FirstMiddle, AcrossSide, HalfWidth) || !HasDrop(Character, FirstMiddle, -AcrossSide, HalfWidth))
            {
                return null;
            }

            bool IsSheer = GetDrop(Character, FirstMiddle + AcrossSide * (HalfWidth + NearDrop)) > SheerDrop && GetDrop(Character, FirstMiddle - AcrossSide * (HalfWidth + NearDrop)) > SheerDrop;
            Vector3 Offset = FirstMiddle - Axis * Vector3.Dot(FirstMiddle, Axis);
            if (!IsUnderFeet(Character, Offset, Axis, Lowest))
            {
                return null;
            }

            if (Vector3.Dot(Axis, WantedDirection) < 0f)
            {
                Axis = -Axis;
            }

            return new NarrowGround(Axis, Offset, IsSheer);
        }

        // The body stands on it, and not on what is beside it. A small gap can be right under it.
        private static bool IsUnderFeet(PlayerCharacter Character, Vector3 Offset, Vector3 Axis, float Lowest)
        {
            foreach (float Way in ListFootWay)
            {
                if (Math.Abs(GetDrop(Character, Offset + Axis * Way)) <= Level + Lowest - LowestSupport)
                {
                    return true;
                }
            }

            return false;
        }

        // Whether a step can end at the place, from the character.
        public static bool HasFoothold(PlayerCharacter Character, Vector3 Place)
        {
            return GetDrop(Character, Place) < LowestStep;
        }

        // How much lower than its feet the ground is there.
        private static float GetDrop(PlayerCharacter Character, Vector3 Place)
        {
            return Character.Movement.Physics.GetGroundDrop(Character, Character.Position.X + Place.X, Character.Position.Y + Place.Y);
        }

        // What nearly every ground is.
        private static bool IsWide(PlayerCharacter Character, float Lowest)
        {
            int Supported = 0;
            for (int D = 0; D < RoughDirections; D++)
            {
                if (GetDrop(Character, GetDirection(D * Directions / RoughDirections) * LookRadius) < Lowest)
                {
                    Supported++;
                }
            }

            return Supported > MostRoughSupport;
        }

        // The way the ground goes on that is the nearest to the one wanted. Zero when it doesn't, or is too wide there.
        private static Vector3 FindWay(PlayerCharacter Character, Vector3 WantedDirection, float Lowest)
        {
            bool[] ArraySupported = new bool[Directions];
            for (int D = 0; D < Directions; D++)
            {
                ArraySupported[D] = GetDrop(Character, GetDirection(D) * LookRadius) < Lowest;
            }

            Vector3 NearestWay = Vector3.Zero;
            float NearestShare = float.MinValue;
            for (int D = 0; D < Directions; D++)
            {
                if (!ArraySupported[D] || ArraySupported[(D + Directions - 1) % Directions])
                {
                    continue;
                }

                int Width = 1;
                while (Width < Directions && ArraySupported[(D + Width) % Directions])
                {
                    Width++;
                }

                Vector3 Way = GetDirection(D + (Width - 1) * .5f);
                float Share = Vector3.Dot(Way, WantedDirection);
                if (Width <= WidestWay && Share > NearestShare)
                {
                    NearestShare = Share;
                    NearestWay = Way;
                }
            }

            return NearestWay;
        }

        private static Vector3 GetDirection(float Step)
        {
            float Angle = Step * MathHelper.TwoPi / Directions;
            return new Vector3(MathF.Sin(Angle), MathF.Cos(Angle), 0f);
        }

        // The middle of what holds the feet across the place, the nearest to it. False where nothing does, where it goes on farther than the feet of the character could tell, or where it isn't
        // as high as them, as on the slope of a roof.
        private static bool GetMiddle(PlayerCharacter Character, Vector3 Place, Vector3 Side, float Lowest, out Vector3 Middle, out float HalfWidth)
        {
            Middle = Place;
            HalfWidth = 0f;
            float Nearest = float.MaxValue;
            float Start = float.NaN;
            for (float Across = -SideReach; Across <= SideReach + SideSpacing; Across += SideSpacing)
            {
                if (Across <= SideReach && GetDrop(Character, Place + Side * Across) < Lowest)
                {
                    if (float.IsNaN(Start))
                    {
                        Start = Across;
                    }

                    continue;
                }

                if (float.IsNaN(Start))
                {
                    continue;
                }

                float End = Across - SideSpacing;
                float Center = (Start + End) * .5f;
                if (Math.Abs(Center) < Nearest)
                {
                    Nearest = Math.Abs(Center);
                    Middle = Place + Side * Center;
                    HalfWidth = (End - Start + SideSpacing) * .5f;
                    // It goes on past what was looked at.
                    if (Start <= -SideReach || End >= SideReach)
                    {
                        HalfWidth = float.MaxValue;
                    }
                }

                Start = float.NaN;
            }

            return HalfWidth * 2f <= Widest && Nearest <= FarthestMiddle && Math.Abs(GetDrop(Character, Middle)) <= Unevenness + Lowest - LowestSupport + Place.Length() * SteepestWay;
        }

        private static bool HasDrop(PlayerCharacter Character, Vector3 Middle, Vector3 Side, float HalfWidth)
        {
            return GetDrop(Character, Middle + Side * (HalfWidth + NearDrop)) > ShallowestDrop || GetDrop(Character, Middle + Side * (HalfWidth + MiddleDrop)) > ShallowestDrop
                || GetDrop(Character, Middle + Side * (HalfWidth + FarDrop)) > ShallowestDrop;
        }
    }
}
