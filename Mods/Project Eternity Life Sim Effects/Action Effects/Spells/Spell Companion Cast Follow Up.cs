using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The trigger of a spell kept by another one came: the one that kept it ends, and it is cast on its user.
    public sealed class SpellCompanionCastFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell KeepingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = KeepingSpell.SpellUser;
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            CastableSpell CompanionCast = new CompanionSpell(KeepingSpell.Choice).CreateCast(SpellUser);
            bool CanTargetUser = CompanionCast.CanTargetSelf(CompanionCast.CastSpell.MaxActions);
            SpellCasts.EndNestedCast();
            SpellUser.ActiveSpells.EndSpell(KeepingSpell);
            Fight.ReportOutcome(new CombatLogLine().AddAction(KeepingSpell.CastSpell.Name).AddText(" lets ").AddAction(CompanionCast.CastSpell.Name).AddText(" go."));
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            if (CanTargetUser)
            {
                ListTarget.Add(SpellUser);
            }

            return new EncounterPartSpellCast(Fight, CompanionCast, ListTarget, CompanionCast.CastSpell.MaxActions);
        }
    }
}
