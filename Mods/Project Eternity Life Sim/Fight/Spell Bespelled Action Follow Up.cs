using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action on the creature in its area under the strongest spell of the other side: an ally under a spell of a foe, or a foe under one of its own side.
    public sealed class SpellBespelledActionFollowUp : SpellFollowUp
    {
        private readonly string TraitPaths;
        private readonly string ActionPath;

        public SpellBespelledActionFollowUp(string TraitPaths, string ActionPath)
        {
            this.TraitPaths = TraitPaths;
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            PlayerCharacter MostBespelled = null;
            int StrongestRank = 0;
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                bool IsInArea = Creature == SpellUser || OverworldEncounter.IsWithinRange(SpellUser, Creature, SpellCastContext.AreaFeet);
                if (Creature.CurrentHP <= 0 || !IsInArea)
                {
                    continue;
                }

                int SpellRank = GetStrongestRank(Fight, SpellUser, Creature);
                if (SpellRank > StrongestRank)
                {
                    MostBespelled = Creature;
                    StrongestRank = SpellRank;
                }
            }

            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            if (MostBespelled != null)
            {
                CastableSpell BespelledAction = new CastableSpell(SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
                ListSequence.Add(new EncounterFollowUpAction(Fight, BespelledAction, MostBespelled));
            }

            return new EncounterOrderedSequences(ListSequence);
        }

        // The rank of the strongest spell of the other side that affects the creature. 0 for none.
        private int GetStrongestRank(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            int StrongestRank = 0;
            bool IsFoe = Fight.Relations.IsHostile(SpellUser, Creature);
            foreach (ActiveSpell AffectingSpell in Creature.ActiveSpells.GetAffectingSpells())
            {
                bool IsFromOtherSide = IsFoe != Fight.Relations.IsHostile(AffectingSpell.SpellUser, Creature);
                if (!AffectingSpell.CastSpell.IsAction() && IsFromOtherSide && HasListedTrait(AffectingSpell))
                {
                    StrongestRank = Math.Max(StrongestRank, AffectingSpell.CastRank);
                }
            }

            return StrongestRank;
        }

        private bool HasListedTrait(ActiveSpell AffectingSpell)
        {
            if (TraitPaths.Length == 0)
            {
                return true;
            }

            foreach (string TraitPath in TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (AffectingSpell.SourceCastableSpell.HasTraitOrTradition(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
