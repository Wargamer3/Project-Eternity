using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hit Points the spell user gains on a degree of the save or of the spell attack: rolled dice, or as many as the Hit Points the target lost to the spell,
    // conditions such as drained included. Temporary ones last until the start of the spell user's next turn, or until spent; the others are Hit Points it regains,
    // as from the fear it feeds on.
    public sealed class SpellUserHitPointsGrant
    {
        public readonly string When;
        public readonly DamagePacket Amount;
        public readonly bool FromHitPointsLost;
        // The Hit Points lost are divided by it, rounded down: 2 for half of them.
        public readonly int LostHitPointsDivisor;
        public readonly bool ExpiresAtTurnStart;
        // The spell user gains them only when the spell kills the target, as a devoured life.
        public readonly bool OnlyWhenTargetDies;
        public readonly bool IsTemporary;
        // The damage types the Hit Points lost count, separated by commas, as the void damage of a spell that also pierces. Empty for all of them.
        public readonly string LostDamageTypes;

        public SpellUserHitPointsGrant(string When, DamagePacket Amount, bool FromHitPointsLost, int LostHitPointsDivisor, string LostDamageTypes, bool ExpiresAtTurnStart,
            bool OnlyWhenTargetDies, bool IsTemporary)
        {
            this.LostDamageTypes = LostDamageTypes;
            this.IsTemporary = IsTemporary;
            this.LostHitPointsDivisor = LostHitPointsDivisor;
            this.OnlyWhenTargetDies = OnlyWhenTargetDies;
            this.When = When;
            this.Amount = Amount;
            this.FromHitPointsLost = FromHitPointsLost;
            this.ExpiresAtTurnStart = ExpiresAtTurnStart;
        }

        // The Hit Points of the loss that count: all of them, or the damage of the listed types, no more than the target lost.
        public int GetCountedLoss(int HitPointsLost, Dictionary<string, int> DicDamageTakenByType)
        {
            if (LostDamageTypes.Length == 0)
            {
                return HitPointsLost;
            }

            int CountedLoss = 0;
            foreach (KeyValuePair<string, int> TakenDamage in DicDamageTakenByType)
            {
                if (BattleCondition.Listed(LostDamageTypes, TakenDamage.Key))
                {
                    CountedLoss += TakenDamage.Value;
                }
            }

            return Math.Min(HitPointsLost, CountedLoss);
        }
    }
}
