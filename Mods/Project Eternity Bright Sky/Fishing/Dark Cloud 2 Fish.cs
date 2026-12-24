using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish the party keeps, in its bag or in its aquarium (BREEDFISH_USED).
    /// </summary>
    public class DarkCloud2Fish
    {
        /// <summary>
        /// The racing abilities (BREEDFISH_STAT).
        /// </summary>
        public enum Stats { Boost, Endurance, Tenacity, Stamina, Battle }

        public enum Sexes { Male, Female }

        public const int StatCount = 5;
        public const int StatLimit = 100;
        public const int StatTotalLimit = 400;
        public const int FullHealth = 100;

        /// <summary>
        /// BREEDFISH_FLAGS.
        /// </summary>
        public const int FlagRaised = 0x1;
        public const int FlagElectric = 0x2;
        public const int FlagFirstClassWon = 0x4;
        public const int FlagFeedLimitReached = 0x80;

        private const int KindCount = 4;
        private const int RoastedValue = 20;
        private const int FirstFeeds = 200;
        private const int FeedsRange = 0x33;

        /// <summary>
        /// What its player called it, empty while it goes by its kind's name.
        /// </summary>
        public string Name;
        public Sexes Sex;
        public int Variety;

        /// <summary>
        /// Its length in tenths of a millimetre (10 for a centimetre), and its weight in grams.
        /// </summary>
        public int Size;
        public int Weight;
        public int Health;
        public int Fatigue;
        public readonly int[] ArrayStat;

        /// <summary>
        /// What is left before it may be fed again, in 60ths of a second.
        /// </summary>
        public int Timer;

        /// <summary>
        /// The meals left before it eats no more, and the ones before a fry born in the aquarium is grown.
        /// </summary>
        public int FeedsLeft;
        public int BreedFeedsLeft;
        public int Flags;
        public int Color;
        public int GrowCount;
        public int RacePlacementFlags;

        /// <summary>
        /// When it was put into the second tank.
        /// </summary>
        public int TankDay;
        public float TankHour;

        public DarkCloud2Fish()
        {
            ArrayStat = new int[StatCount];
            Clear();
        }

        public void Clear()
        {
            Name = string.Empty;
            Sex = Sexes.Male;
            Variety = 0;
            Size = 0;
            Weight = 0;
            Health = 0;
            Fatigue = 0;
            Timer = 0;
            FeedsLeft = 0;
            BreedFeedsLeft = 0;
            Flags = 0;
            Color = 0;
            GrowCount = 0;
            RacePlacementFlags = 0;
            TankDay = 0;
            TankHour = 0f;
            for (int S = 0; S < StatCount; ++S)
            {
                ArrayStat[S] = 0;
            }
        }

        public void Copy(DarkCloud2Fish Source)
        {
            Name = Source.Name;
            Sex = Source.Sex;
            Variety = Source.Variety;
            Size = Source.Size;
            Weight = Source.Weight;
            Health = Source.Health;
            Fatigue = Source.Fatigue;
            Timer = Source.Timer;
            FeedsLeft = Source.FeedsLeft;
            BreedFeedsLeft = Source.BreedFeedsLeft;
            Flags = Source.Flags;
            Color = Source.Color;
            GrowCount = Source.GrowCount;
            RacePlacementFlags = Source.RacePlacementFlags;
            TankDay = Source.TankDay;
            TankHour = Source.TankHour;
            Source.ArrayStat.CopyTo(ArrayStat, 0);
        }

        /// <summary>
        /// A new tour, or the end of one: the fish is no longer tired of the races, and may win again.
        /// </summary>
        public void Rest()
        {
            Fatigue = 0;
            RacePlacementFlags = 0;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write((int)Sex);
            BW.Write(Variety);
            BW.Write(Size);
            BW.Write(Weight);
            BW.Write(Health);
            BW.Write(Fatigue);
            BW.Write(Timer);
            BW.Write(FeedsLeft);
            BW.Write(BreedFeedsLeft);
            BW.Write(Flags);
            BW.Write(Color);
            BW.Write(GrowCount);
            BW.Write(RacePlacementFlags);
            BW.Write(TankDay);
            BW.Write(TankHour);
            foreach (int ActiveStat in ArrayStat)
            {
                BW.Write(ActiveStat);
            }
        }

        public void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            Sex = (Sexes)BR.ReadInt32();
            Variety = BR.ReadInt32();
            Size = BR.ReadInt32();
            Weight = BR.ReadInt32();
            Health = BR.ReadInt32();
            Fatigue = BR.ReadInt32();
            Timer = BR.ReadInt32();
            FeedsLeft = BR.ReadInt32();
            BreedFeedsLeft = BR.ReadInt32();
            Flags = BR.ReadInt32();
            Color = BR.ReadInt32();
            GrowCount = BR.ReadInt32();
            RacePlacementFlags = BR.ReadInt32();
            TankDay = BR.ReadInt32();
            TankHour = BR.ReadSingle();
            for (int S = 0; S < StatCount; ++S)
            {
                ArrayStat[S] = BR.ReadInt32();
            }
        }

        /// <summary>
        /// CopyDataFish: a fish of a kind as an item gives it.
        /// </summary>
        public void Create(DarkCloud2FishKind Kind, Random FishRandom)
        {
            Clear();
            Size = (int)(Kind.BreedSize / 2f + 30.0 * FishRandom.NextDouble() - 10.0 * FishRandom.NextDouble());
            Weight = (int)(400.0 + 500.0 * FishRandom.NextDouble() + 500.0 * FishRandom.NextDouble());
            Sex = (Sexes)FishRandom.Next(2);
            Variety = FishRandom.Next(KindCount);
            Health = FullHealth;
            Kind.ArrayStat.CopyTo(ArrayStat, 0);
            FeedsLeft = FirstFeeds + FishRandom.Next(FeedsRange);
        }

        /// <summary>
        /// GetFishInAquarium: a fish as it is caught, SizeCaught in centimetres.
        /// </summary>
        public void CreateCaught(DarkCloud2FishKind Kind, float SizeCaught, float WeightCaught, Random FishRandom)
        {
            Create(Kind, FishRandom);
            Size = (int)(10f * SizeCaught);
            Weight = (int)WeightCaught;
            ArrayStat[(int)Stats.Battle] += FishRandom.Next(4);
            ArrayStat[(int)Stats.Stamina] += FishRandom.Next(4);
            ArrayStat[(int)Stats.Boost] += FishRandom.Next(3);
            ArrayStat[(int)Stats.Endurance] += FishRandom.Next(3);
            ArrayStat[(int)Stats.Tenacity] += FishRandom.Next(3);
        }

        /// <summary>
        /// A fish keeps the first name its player gave it.
        /// </summary>
        public bool IsNamed
        {
            get
            {
                return Name != string.Empty;
            }
        }

        /// <summary>
        /// Boiled: what a roasted fish is worth more than the others.
        /// </summary>
        public int GetRoastedValue()
        {
            return RoastedValue + Size / 100 + (ArrayStat[(int)Stats.Boost] + ArrayStat[(int)Stats.Endurance] + ArrayStat[(int)Stats.Tenacity]) / 3;
        }

        public bool HasFlag(int Flag)
        {
            return (Flags & Flag) != 0;
        }

        /// <summary>
        /// CalcBreedFishParam.
        /// </summary>
        public int GetStatTotal()
        {
            int Total = 0;
            foreach (int ActiveStat in ArrayStat)
            {
                Total += ActiveStat;
            }

            return Total;
        }

        public void AddHealth(int Amount)
        {
            Health = Math.Min(Math.Max(Health + Amount, 0), FullHealth);
        }

        /// <summary>
        /// CheckParamLimmit: all abilities make 400 at most, what is over taken away at random, and each 100 at most, what is over given to the
        /// lowest one.
        /// </summary>
        public void LimitStats(Random FishRandom)
        {
            int Excess = GetStatTotal() - StatTotalLimit;
            while (Excess > 0)
            {
                int Lowered = FishRandom.Next(StatCount);
                if (ArrayStat[Lowered] > 0)
                {
                    --ArrayStat[Lowered];
                    --Excess;
                }
            }

            for (int S = 0; S < StatCount; ++S)
            {
                while (ArrayStat[S] > StatLimit)
                {
                    int Lowest = 0;
                    for (int L = 1; L < StatCount; ++L)
                    {
                        if (ArrayStat[L] < ArrayStat[Lowest])
                        {
                            Lowest = L;
                        }
                    }

                    ++ArrayStat[Lowest];
                    --ArrayStat[S];
                }
            }
        }
    }
}
