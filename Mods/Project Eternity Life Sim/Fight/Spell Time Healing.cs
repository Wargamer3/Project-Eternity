using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell gives back to the creatures it affects as the time of the world goes by, as every ten minutes (ActiveSpell.CountWorldTime).
    public sealed class SpellTimeHealing
    {
        private const int RoundsPerMinute = 10;

        private readonly int RoundsBetweenHealings;
        private readonly int DiceCount;
        private readonly int DiceFaces;
        // The rounds that went by since the last healing.
        private int CountedRounds;

        public SpellTimeHealing(int Minutes, int DiceCount, int DiceFaces)
        {
            RoundsBetweenHealings = Minutes * RoundsPerMinute;
            this.DiceCount = DiceCount;
            this.DiceFaces = DiceFaces;
        }

        public void PassRounds(int PassedRounds, List<PlayerCharacter> ListCreature)
        {
            CountedRounds += PassedRounds;
            while (CountedRounds >= RoundsBetweenHealings)
            {
                CountedRounds -= RoundsBetweenHealings;
                foreach (PlayerCharacter HealedCreature in ListCreature)
                {
                    Heal(HealedCreature);
                }
            }
        }

        private void Heal(PlayerCharacter HealedCreature)
        {
            if (HealedCreature.CurrentHP <= 0 || HealedCreature.CurrentHP >= HealedCreature.MaxHP)
            {
                return;
            }

            int RolledHitPoints = 0;
            for (int D = 0; D < DiceCount; D++)
            {
                RolledHitPoints += RandomHelper.Next(DiceFaces) + 1;
            }

            HealedCreature.CurrentHP = Math.Min(HealedCreature.MaxHP, HealedCreature.CurrentHP + RolledHitPoints);
        }
    }
}
