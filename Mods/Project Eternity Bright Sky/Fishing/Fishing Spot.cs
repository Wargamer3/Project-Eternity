using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fishing spot (_LOAD_FISHING_DATA): Norune's pond, Matataki's river and lake, Queens' beach or Muska Racka's oasis, with the rectangle the
    /// angler and the line stay in, the water's level and the ground's under it, the fish that swim there and the bait on the hook.
    /// </summary>
    public class FishingSpot
    {
        public enum Spots { NorunePond, MatatakiRiver, MatatakiLake, QueensBeach, MuskaRackaOasis }

        public const float SwimDepth = 12f;
        private const float FishCeiling = 1000f;
        private const float OutOfWaterRise = 5f;
        private const float BaitDrop = 3f;
        private const int UsualFishCount = 5;
        private const int SmallFishCount = 4;
        private const int BaronChance = 5;
        private const int PercentScale = 100;

        /// <summary>
        /// One Garayan in so many fish of the lake and the oasis, by the part of the day (DungeonPartSet.GetTimePeriod: day, evening, night,
        /// morning).
        /// </summary>
        private static readonly int[] ArrayGarayanInterval = { 50, 20, 35, 25 };
        private static readonly int[] ArrayPondKind = { 1, 2, 6, 7 };
        private static readonly int[] ArrayLakeKind = { 2, 4, 6 };
        private static readonly int[] ArrayBeachKind = { 0, 3, 11, 12, 13 };

        public readonly Spots Spot;
        public readonly BoundingBox Bounds;
        public readonly float WaterLevel;
        public readonly float GroundLevel;
        public readonly List<Fish> ListFish;

        /// <summary>
        /// esa_type: the bait on the hook, NoBait for none.
        /// </summary>
        public int Bait;

        public FishingSpot(Spots Spot, float MinimumX, float MinimumZ, float MaximumX, float MaximumZ, float WaterLevel, float GroundLevel)
        {
            this.Spot = Spot;
            Bounds = new BoundingBox(new Vector3(MinimumX, -FishCeiling, MinimumZ), new Vector3(MaximumX, FishCeiling, MaximumZ));
            this.WaterLevel = WaterLevel;
            this.GroundLevel = GroundLevel;
            ListFish = new List<Fish>();
            Bait = FishingBait.NoBait;
        }

        /// <summary>
        /// draw_under_water: the sea off Queens hides its fish and the line under it.
        /// </summary>
        public bool IsUnderWaterDrawn
        {
            get
            {
                return Spot != Spots.QueensBeach;
            }
        }

        public int FishCount
        {
            get
            {
                if (Spot == Spots.NorunePond || Spot == Spots.MuskaRackaOasis)
                {
                    return SmallFishCount;
                }

                return UsualFishCount;
            }
        }

        /// <summary>
        /// The kind of one fish of the spot (FishingLoadFish).
        /// </summary>
        public int ChooseKind(int TimePeriod, Random Randomizer)
        {
            int Percent = Randomizer.Next(PercentScale);
            switch (Spot)
            {
                case Spots.NorunePond:
                    return ArrayPondKind[Randomizer.Next(ArrayPondKind.Length)];

                case Spots.MatatakiRiver:
                    if (Percent < 35)
                    {
                        return 1;
                    }

                    if (Percent < 70)
                    {
                        return 4;
                    }

                    if (Percent < 80)
                    {
                        return 9;
                    }

                    return 10;

                case Spots.QueensBeach:
                    return ArrayBeachKind[Percent * ArrayBeachKind.Length / PercentScale];
            }

            int Period = Math.Max(0, Math.Min(ArrayGarayanInterval.Length - 1, TimePeriod));
            if (Randomizer.Next(ArrayGarayanInterval[Period]) == 0)
            {
                if (Randomizer.Next(BaronChance) == 0)
                {
                    return FishKind.BaronGarayan;
                }

                return FishKind.MardanGarayan;
            }

            if (Spot == Spots.MatatakiLake)
            {
                return ArrayLakeKind[Randomizer.Next(ArrayLakeKind.Length)];
            }

            if (Percent < 40)
            {
                return 14;
            }

            if (Percent < 70)
            {
                return 15;
            }

            return 16;
        }

        /// <summary>
        /// _INIT_FISH: every fish starts in the middle of the rectangle, 12 under the water.
        /// </summary>
        public void PlaceFish(float MinimumX, float MinimumZ, float MaximumX, float MaximumZ)
        {
            foreach (Fish ActiveFish in ListFish)
            {
                ActiveFish.Position = new Vector3((MinimumX + MaximumX) / 2f, WaterLevel - SwimDepth, (MinimumZ + MaximumZ) / 2f);
            }
        }

        public void ReleaseFish()
        {
            foreach (Fish ActiveFish in ListFish)
            {
                ActiveFish.Release();
            }
        }

        /// <summary>
        /// FishingFishStatus: the fish biting the hook or fighting, else the first one nibbling, or null.
        /// </summary>
        public Fish FindFishAtHook()
        {
            Fish NibblingFish = null;
            foreach (Fish ActiveFish in ListFish)
            {
                if (ActiveFish.Action == Fish.Actions.BiteHook || ActiveFish.Action == Fish.Actions.Battle)
                {
                    return ActiveFish;
                }

                if (NibblingFish == null && ActiveFish.Action == Fish.Actions.EatFood)
                {
                    NibblingFish = ActiveFish;
                }
            }

            return NibblingFish;
        }

        /// <summary>
        /// FishingStepFish: with a fish landed only that one moves; the others look for the bait 3 under the hook.
        /// </summary>
        public void Step(Fish LandedFish, Vector3 HookPosition, DungeonCollision Collision)
        {
            if (LandedFish != null)
            {
                LandedFish.Step(Collision);
                return;
            }

            float Radius = 0f;
            if (Bait != FishingBait.NoBait)
            {
                Radius = FishingBait.ArrayBait[Bait].Radius;
            }

            foreach (Fish ActiveFish in ListFish)
            {
                ActiveFish.SetFood(Bait, HookPosition - new Vector3(0f, BaitDrop, 0f), Radius);
                ActiveFish.Step(Collision);
            }
        }

        /// <summary>
        /// FishingCheckUkiHook: the float or the hook left the rectangle or lies on dry land.
        /// </summary>
        public bool IsLineOut(Vector3 FloatPosition, Vector3 HookPosition)
        {
            float Shore = WaterLevel + OutOfWaterRise;
            return Bounds.Contains(FloatPosition) == ContainmentType.Disjoint || Bounds.Contains(HookPosition) == ContainmentType.Disjoint
                || FloatPosition.Y > Shore || HookPosition.Y > Shore;
        }

        public bool IsShallow(Vector3 LinePosition)
        {
            return LinePosition.Y < WaterLevel + OutOfWaterRise;
        }
    }
}
