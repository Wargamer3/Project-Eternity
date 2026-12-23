using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The fish about to bite or on the hook (FISH_DATA), drawn by lot when the line starts to wait: its kind, size and strength.
    /// </summary>
    public class DarkCloud2HookedFish
    {
        private const int BaitWait = 240;
        private const int NothingWait = 100;
        private const float LongestWaitBias = 2f;

        /// <summary>
        /// The Emperor Garayan's meal of the swamp (MardanEventPlace).
        /// </summary>
        private const float EventRecovery = 0.005f;
        private const float EventPull = 0.5f;
        private const float EventSize = 500f;

        private const float ModelLengthScale = 1.05f;
        private const float LongestScale = 4f;
        private const float WidestRate = 1.3f;
        private const float NarrowestRate = 0.6f;
        private const float PullSize = 80f;
        private const float Recovery = 0.01f;
        private const int FreeResilience = 10;
        private const float ResilienceRange = 90f;

        /// <summary>
        /// The kind's number, KindNothing (0) for a bite with nothing at the end, -1 when nothing comes.
        /// </summary>
        public int KindNumber;
        public DarkCloud2FishKind.Affinities Liking;
        public float Size;
        public float Weight;
        public float LengthScale;
        public float WidthScale;
        public float Pull;
        public float VigourRecovery;

        /// <summary>
        /// From -1 (tired) to 1: how hard it pulls the line.
        /// </summary>
        public float Vigour;
        public int Points;

        /// <summary>
        /// The ticks before it touches the bait, or what the lure has to be worked for.
        /// </summary>
        public int WaitTime;

        public DarkCloud2HookedFish()
        {
            KindNumber = -1;
            Liking = DarkCloud2FishKind.Affinities.None;
            Size = 0f;
            Weight = 0f;
            LengthScale = 1f;
            WidthScale = 1f;
            Pull = EventPull;
            VigourRecovery = Recovery;
            Vigour = 0f;
            Points = 0;
            WaitTime = NothingWait;
        }

        /// <summary>
        /// GetRandamNumber: around Center, High three deviations over it; under Floor, anywhere between both.
        /// </summary>
        private static float GetRandomNumber(Random FishingRandom, float Center, float High, float Floor)
        {
            double Radius = Math.Sqrt(-2.0 * Math.Log(1.0 - FishingRandom.NextDouble()));
            float Deviation = (float)(Radius * Math.Cos(2.0 * Math.PI * FishingRandom.NextDouble()));
            float Value = Center + Deviation * (High - Center) / 3f;
            if (Value < Floor)
            {
                Value = Floor + (Center - Floor) * (float)FishingRandom.NextDouble();
            }

            return Value;
        }

        private static float GetAffinityRate(DarkCloud2FishKind.Affinities Affinity)
        {
            return 0.5f * (int)Affinity;
        }

        /// <summary>
        /// The Emperor's meal is on the hook.
        /// </summary>
        public void SetEventFish(DarkCloud2FishingRod Rod)
        {
            KindNumber = DarkCloud2FishTable.KindMardanGarayan;
            Liking = DarkCloud2FishKind.Affinities.Normal;
            Size = EventSize;
            Weight = 0f;
            LengthScale = 1f;
            WidthScale = 1f;
            Points = 0;
            Vigour = 0f;
            VigourRecovery = EventRecovery;
            SetPull(EventPull, Rod);
            WaitTime = NothingWait;
        }

        private void SetPull(float Strength, DarkCloud2FishingRod Rod)
        {
            int Resilience = Math.Max(0, Rod.ResilienceAbility - FreeResilience);
            Pull = Strength / (1f + 2f * Resilience / ResilienceRange);
        }

        /// <summary>
        /// GetUkiWaitTime: the fish that comes for a bait where the hook is. SizeRate is how far it was thrown.
        /// </summary>
        public void Choose(List<DarkCloud2FishingPlace.PlaceFish> ListFish, int Bait, int TimeBand, float SizeRate, DarkCloud2FishingRod Rod, Random FishingRandom)
        {
            KindNumber = -1;
            Liking = DarkCloud2FishKind.Affinities.None;
            WaitTime = NothingWait;
            if (Bait < 0)
            {
                return;
            }

            float RateTotal = 0f;
            foreach (DarkCloud2FishingPlace.PlaceFish ActiveFish in ListFish)
            {
                DarkCloud2FishKind Kind = DarkCloud2FishTable.GetKind(ActiveFish.KindNumber);
                if (Kind == null)
                {
                    ActiveFish.Rate *= 1f - 0.5f * Rod.LuckRate;
                }
                else
                {
                    ActiveFish.Rate *= GetAffinityRate(Kind.GetBaitAffinity(Bait)) * GetAffinityRate(Kind.GetTimeAffinity(TimeBand));
                }

                RateTotal += ActiveFish.Rate;
            }

            float Roll = (float)FishingRandom.NextDouble() * RateTotal;
            DarkCloud2FishingPlace.PlaceFish ChosenFish = null;
            foreach (DarkCloud2FishingPlace.PlaceFish ActiveFish in ListFish)
            {
                if (ActiveFish.Rate <= 0f || Roll < 0f)
                {
                    continue;
                }

                ChosenFish = ActiveFish;
                Roll -= ActiveFish.Rate;
            }

            if (ChosenFish == null || ChosenFish.KindNumber == DarkCloud2FishTable.KindNothing)
            {
                return;
            }

            SetKind(ChosenFish, Bait, SizeRate, Rod, FishingRandom);
        }

        private void SetKind(DarkCloud2FishingPlace.PlaceFish ChosenFish, int Bait, float SizeRate, DarkCloud2FishingRod Rod, Random FishingRandom)
        {
            KindNumber = ChosenFish.KindNumber;
            DarkCloud2FishKind Kind = DarkCloud2FishTable.GetKind(KindNumber);
            Liking = Kind.GetBaitAffinity(Bait);
            float MinimumSize = Kind.MinimumSize * SizeRate;
            Size = GetRandomNumber(FishingRandom, MinimumSize, Kind.MaximumSize * SizeRate, MinimumSize / 2f);
            LengthScale = Math.Min(LongestScale, Size / Kind.BaseSize * ModelLengthScale);
            float WidthRate = Math.Min(WidestRate, GetRandomNumber(FishingRandom, 1f, WidestRate, NarrowestRate));
            WidthScale = LengthScale * WidthRate;
            Weight = WidthRate * Size * Kind.WeightRate;
            Vigour = 0f;
            VigourRecovery = Recovery;
            SetPull(Kind.PullRate * Size / PullSize * WidthRate, Rod);
            Points = (int)(WidthRate * Kind.PointRate * Size);

            float WaitBase = BaitWait;
            if (Rod.IsLureRod)
            {
                Points *= 2;
                WaitBase /= 2f;
            }

            float WaitBias = MathHelper.Clamp(ChosenFish.WaitBias, -LongestWaitBias, LongestWaitBias);
            float WaitExtra = WaitBase / (1f + Math.Abs(WaitBias));
            if (WaitBias < 0f)
            {
                WaitBase *= 1f - WaitBias;
            }
            else
            {
                WaitBase /= 1f + WaitBias;
            }

            WaitTime = (int)WaitBase + (int)((int)WaitExtra * FishingRandom.NextDouble());
        }

        /// <summary>
        /// GetUkiPokeTime: how long it touches the bait before it takes it; the less it likes it, the longer.
        /// </summary>
        public int GetNibbleTime(Random FishingRandom)
        {
            switch (Liking)
            {
                case DarkCloud2FishKind.Affinities.Low:
                    return (int)(60.0 * FishingRandom.NextDouble()) + 100;

                case DarkCloud2FishKind.Affinities.Normal:
                    return (int)(50.0 * FishingRandom.NextDouble()) + 50;

                case DarkCloud2FishKind.Affinities.High:
                    return (int)(30.0 * FishingRandom.NextDouble()) + 30;

                default:
                    KindNumber = -1;
                    return 5;
            }
        }
    }
}
