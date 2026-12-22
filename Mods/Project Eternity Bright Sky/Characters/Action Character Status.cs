using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character's conditions (CHARA_DATA.status_attr and status_time, CBattleCharaInfo's poison count) and how they run out
    /// (CBattleCharaInfo::StatusParamStep): poison takes 2% of the highest life every 120 ticks while above 1; power, slow, stop and
    /// petrification run out with their own timers; curse and thirst stay until cured.
    /// </summary>
    public class ActionCharacterStatus
    {
        public const int Poison = 0x01;
        public const int Slow = 0x02;
        public const int Curse = 0x04;
        public const int Stop = 0x08;
        public const int Power = 0x10;
        public const int Stone = 0x20;
        public const int Dry = 0x40;
        public const int All = 0x7F;

        /// <summary>
        /// The bad ones (CheckBadStatus): all but power.
        /// </summary>
        public const int Bad = All & ~Power;

        /// <summary>
        /// The timers of status_time: power, slow, stop and petrification.
        /// </summary>
        private const int TimePower = 0;
        private const int TimeSlow = 1;
        private const int TimeStop = 2;
        private const int TimeStone = 3;
        private const int TimeCount = 4;

        /// <summary>
        /// PAL_TIMING(100, 120): the ticks between two bites of poison, and the share of the highest life each takes.
        /// </summary>
        public const int PoisonTicks = 120;
        public const float PoisonRate = 0.02f;

        /// <summary>
        /// The timers CheckDamage gives a monster's hit (3600 slow, 900 petrification, 300 stop) and an item gives (PAL_TIMING(750, 900)).
        /// </summary>
        public const int HitSlowTicks = 3600;
        public const int HitStoneTicks = 900;
        public const int HitStopTicks = 300;
        public const int ItemTicks = 900;

        /// <summary>
        /// CheckStatusError: the palette pulses of the timed conditions, every 45 ticks.
        /// </summary>
        public const int PulseTicks = 45;

        /// <summary>
        /// The bits of the conditions that hold the character in place (the hold program 550 waits while one is on).
        /// </summary>
        public const int Immobile = Stop | Stone;

        private readonly int[] ArrayTime;

        public int Flags;
        public int PoisonCount;

        /// <summary>
        /// DngStatus.status_count: the ticks toward the next palette pulse.
        /// </summary>
        public int PulseCount;

        public ActionCharacterStatus()
        {
            ArrayTime = new int[TimeCount];
            Flags = 0;
            PoisonCount = 0;
            PulseCount = 0;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Flags);
            BW.Write(PoisonCount);
            foreach (int ActiveTime in ArrayTime)
            {
                BW.Write(ActiveTime);
            }
        }

        public void Load(BinaryReader BR)
        {
            Flags = BR.ReadInt32();
            PoisonCount = BR.ReadInt32();
            for (int T = 0; T < TimeCount; ++T)
            {
                ArrayTime[T] = BR.ReadInt32();
            }
        }

        public bool Has(int Status)
        {
            return (Flags & Status) != 0;
        }

        /// <summary>
        /// SetCharaStatusAttirbute in ADD mode: power wards poison and slow off, and cures them when it comes.
        /// </summary>
        public void Add(int Status)
        {
            if ((Flags & Power) != 0)
            {
                Status &= ~(Poison | Slow);
            }

            if ((Status & Power) != 0)
            {
                Status &= ~(Poison | Slow);
                Flags &= ~(Poison | Slow);
            }

            Flags |= Status;
        }

        /// <summary>
        /// SetCharaStatusAttirbuteVol: adds the conditions, then sets the timer of each timed one.
        /// </summary>
        public void Add(int Status, int Ticks)
        {
            Add(Status);
            if ((Status & Power) != 0)
            {
                ArrayTime[TimePower] = Ticks;
            }

            if ((Status & Slow) != 0)
            {
                ArrayTime[TimeSlow] = Ticks;
            }

            if ((Status & Stop) != 0)
            {
                ArrayTime[TimeStop] = Ticks;
            }

            if ((Status & Stone) != 0)
            {
                ArrayTime[TimeStone] = Ticks;
            }
        }

        public void Clear(int Status)
        {
            Flags &= ~Status;
        }

        /// <summary>
        /// The item cure of MenuUseItemCheckFunc, which adds a timed condition with its own timer: stop and petrification share the stop one.
        /// </summary>
        public void AddFromItem(int Status)
        {
            Add(Status);
            if ((Status & Power) != 0)
            {
                ArrayTime[TimePower] = ItemTicks;
            }

            if ((Status & Slow) != 0)
            {
                ArrayTime[TimeSlow] = ItemTicks;
            }

            if ((Status & (Stop | Stone)) != 0)
            {
                ArrayTime[TimeStop] = ItemTicks;
            }
        }

        /// <summary>
        /// CBattleCharaInfo::StatusParamStep for one tick: the poison's bite (returned, 0 for none) on Life out of MaximumLife, then the
        /// timers. Power running out is told by IsPowerOver.
        /// </summary>
        public int Step(ref int Life, int MaximumLife)
        {
            int PoisonDamage = 0;
            if ((Flags & Poison) != 0)
            {
                ++PoisonCount;
                if (PoisonCount >= PoisonTicks && Life > 1)
                {
                    int Damage = (int)Math.Ceiling(PoisonRate * MaximumLife);
                    int NewLife = Life - Damage;
                    if (NewLife < 1)
                    {
                        Damage = Math.Max(1, Life - 1);
                        NewLife = 1;
                    }

                    Life = NewLife;
                    PoisonCount = 0;
                    PoisonDamage = Damage;
                }
            }

            StepTimer(Power, TimePower);
            StepTimer(Slow, TimeSlow);
            StepTimer(Stop, TimeStop);
            StepTimer(Stone, TimeStone);
            return PoisonDamage;
        }

        private void StepTimer(int Status, int Timer)
        {
            if ((Flags & Status) == 0)
            {
                return;
            }

            --ArrayTime[Timer];
            if (ArrayTime[Timer] <= 0)
            {
                ArrayTime[Timer] = 0;
                Flags &= ~Status;
            }
        }
    }
}
