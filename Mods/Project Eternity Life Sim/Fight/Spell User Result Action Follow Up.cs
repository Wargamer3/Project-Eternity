using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action on itself, once, at the rank of the spell, when at least one creature with one of the traits has the result.
    public sealed class SpellUserResultActionFollowUp : SpellFollowUp
    {
        private readonly string When;
        private readonly string TraitPaths;
        private readonly string ActionPath;

        public SpellUserResultActionFollowUp(string When, string TraitPaths, string ActionPath)
        {
            this.When = When;
            this.TraitPaths = TraitPaths;
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (LastingSpell.HasSaveResult(ReachedCreature, When) && HasListedTrait(ReachedCreature))
                {
                    CastableSpell UserAction = new CastableSpell(LastingSpell.SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
                    ListSequence.Add(new EncounterFollowUpAction(Fight, UserAction, LastingSpell.SpellUser));
                    break;
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }

        private bool HasListedTrait(PlayerCharacter Creature)
        {
            if (TraitPaths.Length == 0)
            {
                return true;
            }

            foreach (string TraitPath in TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Creature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
