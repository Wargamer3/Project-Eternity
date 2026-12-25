using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user loses Hit Points equal to its level.
    public sealed class SpellUserHitPointLossFollowUp : SpellFollowUp
    {
        public SpellUserHitPointLossFollowUp()
        {
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" loses ").AddNumber(SpellUser.Level).AddText(" HP."));
            return new EncounterHurt(Fight, new HurtEvent(SpellUser, null, SpellUser.Level, false, 1, 1, false, false));
        }
    }
}
