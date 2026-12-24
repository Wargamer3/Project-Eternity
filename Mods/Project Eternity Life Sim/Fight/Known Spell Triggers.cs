namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spells on a creature would do to it for an action it considers, among those whose trigger it knows (ActiveSpell.IsTriggerKnown), for its menus and for the AI.
    // A move is answered once it ends: one it considers counts as its whole Speed.
    public static class KnownSpellTriggers
    {
        // What the menu says of an action such spells answer. Empty when none does.
        public static string GetWarning(Skirmish Fight, CreatureAction ConsideredAction)
        {
            string Warning = string.Empty;
            foreach (ActiveSpell AffectingSpell in ConsideredAction.ActingCreature.ActiveSpells.GetAffectingSpells())
            {
                int Damage = GetSpellAnswerDamage(Fight, AffectingSpell, ConsideredAction);
                if (Damage > 0)
                {
                    Warning += AffectingSpell.CastSpell.Name + " would answer (about " + Damage + " damage). ";
                }
            }

            return Warning;
        }

        // The average damage these spells would deal for the action. 0 when none answers it.
        public static int GetAnswerDamage(Skirmish Fight, CreatureAction ConsideredAction)
        {
            int Damage = 0;
            foreach (ActiveSpell AffectingSpell in ConsideredAction.ActingCreature.ActiveSpells.GetAffectingSpells())
            {
                Damage += GetSpellAnswerDamage(Fight, AffectingSpell, ConsideredAction);
            }

            return Damage;
        }

        private static int GetSpellAnswerDamage(Skirmish Fight, ActiveSpell AffectingSpell, CreatureAction ConsideredAction)
        {
            if (!AffectingSpell.IsTriggerKnown)
            {
                return 0;
            }

            PlayerCharacter ActingCreature = ConsideredAction.ActingCreature;
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            ConsideredAction.BeginsHostility = ConsideredAction.ListFoe.Count > 0;
            Params.SpellCasts.BeginNestedCast();
            Params.BattleContext.Fight = Fight;
            Params.BattleContext.TriggeringAction = ConsideredAction;
            int Damage = CastableSpell.GetAverageDamage(AffectingSpell.SourceCastableSpell.PrepareMoment(AffectingSpell, ActingCreature, LifeSimRequirement.UsesAnActionRequirementName));
            if (ConsideredAction.HasTrait(CreatureAction.MoveTrait))
            {
                FramedPoint Place = FramedPoint.GetPlaceOf(ActingCreature);
                float RoundUnits = ActingCreature.Combat.ActionHistory.UnitsMovedThisRound + PracticeMath.StrideUnits(ActingCreature);
                Params.BattleContext.FinishedMove = new CreatureMove(ActingCreature, Place, Place, RoundUnits);
                Damage += CastableSpell.GetAverageDamage(AffectingSpell.SourceCastableSpell.PrepareMoment(AffectingSpell, ActingCreature, LifeSimRequirement.FinishedMoveRequirementName));
            }

            Params.SpellCasts.EndNestedCast();
            return Damage;
        }
    }
}
