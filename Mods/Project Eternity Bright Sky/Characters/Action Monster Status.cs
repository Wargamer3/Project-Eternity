using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The conditions a hit leaves on a monster of Dark Cloud 2 (MONSTER_STATUS_ATTR) and how they run out (CActiveMonster::CheckStatusAttr): poison takes 4%
    /// of its highest life every 120 ticks, never the last point; slow halves its motions; stop and petrification hold it, and each hit shortens them.
    /// </summary>
    public class ActionMonsterStatus
    {
        /// <summary>
        /// The bits its action script reads (_GET_STS_ATTR).
        /// </summary>
        public const int Poison = 0x01;
        public const int Slow = 0x02;
        public const int Stop = 0x08;
        public const int Stone = 0x20;
        private const int Held = Stop | Stone;

        private const int PoisonTicks = 120;
        private const float PoisonRate = 0.04f;
        private const int StopTicks = 300;
        private const int StoneTicks = 900;
        private const int SlowTicks = 1800;
        private const int HitTicks = 90;
        private const int PulseTicks = 45;
        private const int PoisonPulseTicks = 30;
        public const float SlowRate = 0.5f;

        private int Flags;
        private int PoisonCount;
        private int HeldTime;
        private int SlowTime;

        public ActionMonsterStatus()
        {
            Clear();
        }

        public bool IsHeld
        {
            get
            {
                return (Flags & Held) != 0;
            }
        }

        public bool IsSlow
        {
            get
            {
                return (Flags & Slow) != 0;
            }
        }

        public void Clear()
        {
            Flags = 0;
            PoisonCount = 0;
            HeldTime = 0;
            SlowTime = 0;
        }

        public int GetFlags(int Mask)
        {
            return Flags & Mask;
        }

        /// <summary>
        /// A hit wakes a held monster 90 ticks sooner.
        /// </summary>
        public void ShortenHold()
        {
            if (!IsHeld)
            {
                return;
            }

            HeldTime -= HitTicks;
            if (HeldTime <= 0)
            {
                EndHold();
            }
        }

        /// <summary>
        /// What a hit's conditions (ActionHit.Status) leave on a monster, each when it does not resist it and the roll out of 100 is within its chance.
        /// </summary>
        public void AddFromHit(int HitStatus, int Resists, int Chance, Random StatusRandom)
        {
            int Conditions = HitStatus & ~Resists;
            if ((Conditions & ActionHit.StatusPoison) != 0 && Chance >= StatusRandom.Next(100))
            {
                Flags |= Poison;
                PoisonCount = PoisonTicks;
            }

            if ((Conditions & ActionHit.StatusStop) != 0 && !IsHeld && Chance >= StatusRandom.Next(100))
            {
                Flags |= Stop;
                HeldTime = StopTicks;
            }

            if ((Conditions & ActionHit.StatusStone) != 0 && (Flags & Stone) == 0 && Chance >= StatusRandom.Next(100))
            {
                Flags |= Stone;
                HeldTime = StoneTicks;
            }

            if ((Conditions & ActionHit.StatusSlow) != 0 && Chance >= StatusRandom.Next(100))
            {
                Flags |= Slow;
                SlowTime = SlowTicks;
            }
        }

        /// <summary>
        /// One tick: the life left after the poison's bite, then the timers, each condition pulsing in its colour every 45 ticks.
        /// </summary>
        public int Step(int Life, int MaximumLife, ActionPalette Palette)
        {
            int NewLife = Life;
            if ((Flags & Poison) != 0)
            {
                ++PoisonCount;
                if (PoisonCount >= PoisonTicks)
                {
                    PoisonCount = 0;
                    Palette.Set(0x60, 0x20, 0x60, 1, PoisonPulseTicks, 0);
                    if (Life > 0)
                    {
                        NewLife = Math.Max(1, (int)(Life - PoisonRate * MaximumLife));
                    }
                }
            }

            if (IsHeld)
            {
                if (HeldTime % PulseTicks == 0)
                {
                    Palette.Set(0x20, 0x20, 0x20, 1, PulseTicks, 0);
                }

                --HeldTime;
                if (HeldTime <= 0)
                {
                    EndHold();
                }
            }

            if (IsSlow)
            {
                if (SlowTime % PulseTicks == 0)
                {
                    Palette.Set(0xA0, 0x40, 0xA0, 1, PulseTicks, 0);
                }

                --SlowTime;
                if (SlowTime <= 0)
                {
                    SlowTime = 0;
                    Flags &= ~Slow;
                }
            }

            return NewLife;
        }

        private void EndHold()
        {
            HeldTime = 0;
            Flags &= ~Held;
        }
    }
}
