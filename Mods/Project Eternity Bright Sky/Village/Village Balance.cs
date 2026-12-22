using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CEditMap::GroundBalance: the four grounds of Balance Valley, which hold each other up two by two. The one that carries more goes down and the other
    /// up as much, with all that stands on them.
    /// </summary>
    public class VillageBalance
    {
        public const int GroundCount = 4;
        public const int NoGround = -1;

        /// <summary>
        /// Two grounds nearer than WeightTolerance are level; each weight past it moves them by HeightRate, up to MaximumDifference.
        /// </summary>
        private const int WeightTolerance = 4;
        private const int MaximumDifference = 30;
        private const float HeightRate = 4f;

        /// <summary>
        /// The part of its way a ground is still drawn away from its place after each tick, and the way too short to be seen.
        /// </summary>
        private const float LeftRiseRate = 0.75f;
        private const float SeenRise = 0.05f;

        /// <summary>
        /// The map's parts that carry the grounds, in the order of the village's fixed parts.
        /// </summary>
        public static readonly string[] ArrayGroundName = { "p09_g0201", "p09_g0201-1", "p08_g0201", "p08_g0201-1" };

        public readonly int[] ArrayWeight;

        /// <summary>
        /// How far above its place each ground is drawn, on its way there.
        /// </summary>
        public readonly float[] ArrayShownRise;

        public VillageBalance()
        {
            ArrayWeight = new int[GroundCount];
            ArrayShownRise = new float[GroundCount];
        }

        /// <summary>
        /// The ground a part stands on, through the first of the parts under it.
        /// </summary>
        public static int GetGround(List<VillagePlacedPart> ListPlacedPart, VillagePlacedPart PlacedPart)
        {
            VillagePlacedPart Ground = PlacedPart;
            while (Ground.ListBase.Count > 0)
            {
                Ground = Ground.ListBase[0];
            }

            for (int G = 0; G < GroundCount; ++G)
            {
                if (ListPlacedPart[G] == Ground)
                {
                    return G;
                }
            }

            return NoGround;
        }

        public void Weigh(List<VillagePlacedPart> ListPlacedPart)
        {
            Array.Clear(ArrayWeight, 0, GroundCount);
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                int Ground = GetGround(ListPlacedPart, ActivePart);
                if (Ground != NoGround)
                {
                    ArrayWeight[Ground] += ActivePart.Part.Weight;
                }
            }
        }

        /// <summary>
        /// How much more a ground carries than the one it holds up, 0 when they are level.
        /// </summary>
        public int GetExcess(int Ground)
        {
            int OtherGround = Ground + 1;
            if (Ground % 2 != 0)
            {
                OtherGround = Ground - 1;
            }

            int Excess = ArrayWeight[Ground] - ArrayWeight[OtherGround];
            if (Math.Abs(Excess) < WeightTolerance)
            {
                return 0;
            }

            return Excess;
        }

        /// <summary>
        /// BalanceCheck.
        /// </summary>
        public bool IsLevel
        {
            get
            {
                return GetExcess(0) == 0 && GetExcess(2) == 0;
            }
        }

        public float GetHeight(int Ground)
        {
            return -HeightRate * Math.Clamp(GetExcess(Ground), -MaximumDifference, MaximumDifference);
        }

        /// <summary>
        /// A ground is drawn nearer to its place; whether it was away from it.
        /// </summary>
        public bool StepRise(int Ground)
        {
            if (ArrayShownRise[Ground] == 0f)
            {
                return false;
            }

            ArrayShownRise[Ground] *= LeftRiseRate;
            if (Math.Abs(ArrayShownRise[Ground]) < SeenRise)
            {
                ArrayShownRise[Ground] = 0f;
            }

            return true;
        }
    }
}
