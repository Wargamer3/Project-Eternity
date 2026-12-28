using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lasting spell goes to another creature and leaves those it was on, as a weapon that finds another opponent.
    public sealed class SpellPartnerChangeFollowUp : SpellFollowUp
    {
        private readonly PlayerCharacter NewPartner;

        public SpellPartnerChangeFollowUp(PlayerCharacter NewPartner)
        {
            this.NewPartner = NewPartner;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            CharacterActiveSpells UserSpells = LastingSpell.SpellUser.ActiveSpells;
            List<PlayerCharacter> ListFormerPartner = new List<PlayerCharacter>(LastingSpell.ListAffected);
            if (!ListFormerPartner.Contains(NewPartner))
            {
                UserSpells.AddAffectedCreature(LastingSpell, NewPartner);
            }

            foreach (PlayerCharacter FormerPartner in ListFormerPartner)
            {
                if (FormerPartner != NewPartner)
                {
                    UserSpells.EndForCreature(LastingSpell, FormerPartner);
                }
            }

            Fight.ReportOutcome(new CombatLogLine().AddAction(LastingSpell.CastSpell.Name).AddText(" goes to ").AddCombatant(NewPartner).AddText("."));
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
