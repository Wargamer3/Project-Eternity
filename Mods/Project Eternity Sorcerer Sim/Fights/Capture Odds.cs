using System;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// How likely a weakened creature is to go into a card, in percent: the fewer Hit Points it has left, the better.
    /// </summary>
    public static class CaptureOdds
    {
        // Nobody can capture it before it is this weak.
        private const float WeakShare = 0.5f;
        private const float HighestOdds = 75f;
        private const float LostAtFullLife = 100f;
        // For one that is held, on the ground or frightened.
        private const int HelplessBonus = 10;
        private const int LevelPenalty = 10;
        // It knows what the card is after it broke out of one.
        private const int FailurePenalty = 10;
        private const int LowestPercent = 5;
        private const int HighestPercent = 95;

        public static bool IsWeak(PlayerCharacter Creature)
        {
            return Creature.CurrentHP > 0 && Creature.CurrentHP <= Creature.MaxHP * WeakShare;
        }

        // FailureCount: how many times it already broke out in this fight.
        public static int GetPercent(PlayerCharacter Creature, PlayerCharacter CapturingBody, int FailureCount)
        {
            int Percent = Convert.ToInt32(HighestOdds - LostAtFullLife * Creature.CurrentHP / Creature.MaxHP);
            if (Creature.Combat.Grabbed || Creature.Combat.Prone || Creature.Combat.Frightened > 0)
            {
                Percent += HelplessBonus;
            }

            Percent -= Math.Max(0, Creature.Level - CapturingBody.Level) * LevelPenalty + FailureCount * FailurePenalty;
            return Math.Clamp(Percent, LowestPercent, HighestPercent);
        }
    }
}
