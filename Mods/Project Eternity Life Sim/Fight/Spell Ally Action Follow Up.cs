using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action, at the rank of the spell, on the most wounded of its allies or itself within the range of the spell, besides those it reached.
    // Nobody gets it when none of them needs it.
    public sealed class SpellAllyActionFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;

        public SpellAllyActionFollowUp(string ActionPath)
        {
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            CastableSpell AllyAction = new CastableSpell(SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
            int RangeFeet = Math.Max(SpellCastContext.RangeFeet, 5);
            PlayerCharacter MostWounded = null;
            foreach (PlayerCharacter Ally in Fight.Bodies)
            {
                int HitPointsMissing = Ally.MaxHP - Ally.CurrentHP;
                bool IsAlly = Ally == SpellUser || Fight.Relations.IsAllied(SpellUser, Ally);
                if (!IsAlly || Ally.CurrentHP <= 0 || HitPointsMissing <= 0 || ListReachedCreature.Contains(Ally))
                {
                    continue;
                }

                bool IsWithinRange = Ally == SpellUser || OverworldEncounter.IsWithinRange(SpellUser, Ally, RangeFeet);
                if (IsWithinRange && (MostWounded == null || HitPointsMissing > MostWounded.MaxHP - MostWounded.CurrentHP) && AllyAction.Suits(Fight, Ally, 0))
                {
                    MostWounded = Ally;
                }
            }

            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            if (MostWounded != null)
            {
                ListSequence.Add(new EncounterFollowUpAction(Fight, AllyAction, MostWounded));
            }

            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
