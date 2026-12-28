using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell that takes hold of a creature is worth to the AI beyond the conditions it gives: a servant, one that takes someone for someone else, or one that has to use its
    // last actions again.
    public static class SpellMindAI
    {
        // Using an action again is worse than choosing one, but often still does something.
        private const int RepeatedActionPercent = 15;
        private const int WholeTurnPercent = 100;
        // One that strikes at a friend finds out before long.
        private const int MistakenTurnPercent = 50;

        // Counts them for the degree of the save of the creature. A spell without a save takes hold of it for sure.
        public static void AddMindEffectsAI(WeakenedCreatureAI WeakenedCreature, Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter Creature, StrikeDegree RolledDegree)
        {
            ActiveSpell PreviewSpell = SpellCastContext.LastingSpell;
            if (PreviewSpell.ActionLock != null && Creature.Combat.ListTurnAction.Count > 0)
            {
                int LockedCount = Math.Min(Creature.Combat.ListTurnAction.Count, PreviewSpell.ActionLock.GetCount(RolledDegree));
                WeakenedCreature.AddLostShare(RepeatedActionPercent * LockedCount);
            }

            bool TakesHold = SpellCastContext.Defense == Spell.Defenses.None || RolledDegree == StrikeDegree.Failure || RolledDegree == StrikeDegree.CriticalFailure;
            if (!TakesHold)
            {
                return;
            }

            if (PreviewSpell.TakesMinion)
            {
                WeakenedCreature.AddServitude();
            }

            if (PreviewSpell.Deceit != null && Creature.Combat.DeceivingSpell == null)
            {
                AddDeceitAI(WeakenedCreature, Fight, PreviewSpell.Deceit, Creature);
            }
        }

        // A creature that no longer attacks the spell user turns to its other foes, if it has any.
        private static void AddDeceitAI(WeakenedCreatureAI WeakenedCreature, Skirmish Fight, SpellDeceit Deceit, PlayerCharacter Creature)
        {
            int FoeCount = 0;
            bool HasFriend = false;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 || Combatant == Creature)
                {
                    continue;
                }

                if (Fight.Relations.IsHostile(Creature, Combatant))
                {
                    FoeCount++;
                }
                else if (Fight.Relations.IsAlly(Creature, Combatant))
                {
                    HasFriend = true;
                }
            }

            if (Deceit.HidesSpellUser || Deceit.SpellUserLooksLikeFriend)
            {
                WeakenedCreature.AddLostShare(WholeTurnPercent / Math.Max(1, FoeCount));
            }

            if (Deceit.FriendLooksLikeFoe && HasFriend)
            {
                WeakenedCreature.AddTurnForFoes(0, MistakenTurnPercent);
            }
        }
    }
}
