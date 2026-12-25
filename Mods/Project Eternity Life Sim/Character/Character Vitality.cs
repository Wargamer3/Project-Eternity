using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character lives and acts on: its Hit Points, the attacks it made this turn and the reaction it has left. A creature that lives by its master's life, as a spirit
    // bound to it, has its master's instead of its own: what hurts, heals or tires one of them does it to both.
    public sealed class CharacterVitality
    {
        // The one whose life it is: it falls when no Hit Points are left.
        public readonly PlayerCharacter Holder;
        public int CurrentHP;
        public int MaxHP;
        public int StrikesThisTurn;
        public int ReactionLeft;
        // The other creature that lives by it. Null for a life of its own.
        public PlayerCharacter Sharer;
        // When one effect hurts both, the lesser amount counts instead of the greater one, for the reaction they share.
        public bool SparesWorst;
        // The last effect that hurt or healed one of them, and how much it did to each: what reaches both counts once, for the most.
        private ActiveSpell LastEffect;
        private int LastEffectRound;
        private int LastEffectTurn;
        private bool LastEffectHeals;
        private int HolderAmount;
        private int SharerAmount;

        public CharacterVitality(PlayerCharacter Holder)
        {
            this.Holder = Holder;
            ReactionLeft = 1;
        }

        // The other creature that lives by the same life. Null when there is none.
        public PlayerCharacter GetOther(PlayerCharacter Creature)
        {
            if (Creature == Holder)
            {
                return Sharer;
            }

            return Holder;
        }

        // What the effect already did to the other creature beyond what it did to this one: that part of what it does to this one doesn't count again.
        public int GetAlreadyCounted(PlayerCharacter Creature, ActiveSpell Effect, bool Heals)
        {
            if (Sharer == null || Effect == null || !IsLastEffect(Creature, Effect, Heals))
            {
                return 0;
            }

            if (SparesBoth(Creature, Heals))
            {
                return int.MaxValue;
            }

            if (Creature == Holder)
            {
                return Math.Max(0, SharerAmount - HolderAmount);
            }

            return Math.Max(0, HolderAmount - SharerAmount);
        }

        // True when the reaction they share would have the effect that already hurt the other one count for the lesser amount.
        private bool SparesBoth(PlayerCharacter Creature, bool Heals)
        {
            int OtherAmount = HolderAmount;
            if (Creature == Holder)
            {
                OtherAmount = SharerAmount;
            }

            return SparesWorst && !Heals && ReactionLeft > 0 && OtherAmount > 0;
        }

        // Remembers what the effect does to the creature, and returns the part of it that counts. Less than 0 for Hit Points that come back.
        public int CountOnce(PlayerCharacter Creature, ActiveSpell Effect, bool Heals, int Amount)
        {
            if (Sharer == null || Effect == null)
            {
                return Amount;
            }

            if (IsLastEffect(Creature, Effect, Heals) && SparesBoth(Creature, Heals))
            {
                --ReactionLeft;
                int OtherAmount = Math.Max(HolderAmount, SharerAmount);
                HolderAmount = Amount;
                SharerAmount = Amount;
                // What the other one already took beyond this amount comes back.
                return Math.Min(0, Amount - OtherAmount);
            }

            int AlreadyCounted = GetAlreadyCounted(Creature, Effect, Heals);
            if (!IsLastEffect(Creature, Effect, Heals))
            {
                LastEffect = Effect;
                LastEffectRound = GetRound(Creature);
                LastEffectTurn = GetTurn(Creature);
                LastEffectHeals = Heals;
                HolderAmount = 0;
                SharerAmount = 0;
            }

            if (Creature == Holder)
            {
                HolderAmount += Amount;
            }
            else
            {
                SharerAmount += Amount;
            }

            return Math.Max(0, Amount - AlreadyCounted);
        }

        // The same spell on the same turn: a cloud that burns them again on the next one is counted again.
        private bool IsLastEffect(PlayerCharacter Creature, ActiveSpell Effect, bool Heals)
        {
            return LastEffect == Effect && LastEffectHeals == Heals && LastEffectRound == GetRound(Creature) && LastEffectTurn == GetTurn(Creature);
        }

        private static int GetRound(PlayerCharacter Creature)
        {
            if (Creature.Combat.CombatEncounter == null)
            {
                return 0;
            }

            return Creature.Combat.CombatEncounter.Fight.Round;
        }

        private static int GetTurn(PlayerCharacter Creature)
        {
            if (Creature.Combat.CombatEncounter == null)
            {
                return 0;
            }

            return Creature.Combat.CombatEncounter.Fight.Turn;
        }
    }
}
