using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion that lives by the life of the spell user goes on with an action of its own on the creature the spell reached.
    public sealed class SpellCompanionActionFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;
        private readonly bool SharesAttackPenalty;

        public SpellCompanionActionFollowUp(string ActionPath, bool SharesAttackPenalty)
        {
            this.ActionPath = ActionPath;
            this.SharesAttackPenalty = SharesAttackPenalty;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter Companion = Fight.GetLifeSharer(SpellCastContext.LastingSpell.SpellUser);
            if (Companion == null)
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            PlayerCharacter Target = Companion;
            if (ListReachedCreature.Count > 0)
            {
                Target = ListReachedCreature[0];
            }

            CastableSpell CompanionAction = new CastableSpell(Companion, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
            return new EncounterCompanionAction(Fight, CompanionAction, Target, SharesAttackPenalty);
        }
    }
}
