namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature spends an Interact action, or a concentrate one, at ending the first of its conditions that end that way. Each one spent counts; the last ends the condition.
    // It can also pull at a weapon left in a creature beside it.
    public sealed class EndConditionManeuver : EncounterManeuver
    {
        private const int PullReachFeet = 5;

        private readonly bool Concentrates;

        public EndConditionManeuver(bool Concentrates)
            : base(true, true, false, true)
        {
            this.Concentrates = Concentrates;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            foreach (PlayerCharacter Combatant in Character.Combat.CombatEncounter.Fight.Bodies)
            {
                if (GetEndedCondition(Character, Combatant) != null)
                {
                    return true;
                }
            }

            return false;
        }

        // The condition of the creature the character can work at. Null for none.
        private ActiveCondition GetEndedCondition(PlayerCharacter Character, PlayerCharacter Target)
        {
            if (Target == Character)
            {
                return ConditionRules.GetInteractEndableCondition(Character, Concentrates);
            }

            if (Concentrates || Character.Combat.IsRestrained() || CombatFrame.Distance(Character, Target) > OverworldEncounter.GetReachUnits(Character, Target, PullReachFeet))
            {
                return null;
            }

            return Character.Combat.CombatEncounter.LodgedWeapons.GetConditionOn(Target);
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return GetEndedCondition(Character, Target) != null;
        }

        // The spell that gave the condition can act on the creature once it is rid of it, as the guilt of one that killed a bird of good fortune.
        private static void ActAfterwards(Skirmish Fight, PlayerCharacter Target, ActiveSpell GivingSpell)
        {
            if (GivingSpell == null || !GivingSpell.SpellUser.ActiveSpells.IsLasting(GivingSpell))
            {
                return;
            }

            if (GivingSpell.SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.SpellConditionWorkedOffRequirementName))
            {
                GivingSpell.SourceCastableSpell.ApplyMoment(Fight, GivingSpell, Target, LifeSimRequirement.SpellConditionWorkedOffRequirementName, true);
            }
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            ActiveCondition EndedCondition = GetEndedCondition(Character, Target);
            ConditionRules.NoteInteraction(Character, EndedCondition);
            if (EndedCondition.InteractionCheck.Length > 0)
            {
                StrikeDegree Degree = ConditionRules.GetInteractionDegree(Character, EndedCondition, Natural);
                if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
                {
                    string CheckText = " check to end ";
                    if (ConditionRules.IsSave(EndedCondition.InteractionCheck))
                    {
                        CheckText = " save to end ";
                    }

                    Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" fails the ").AddAction(EndedCondition.InteractionCheck).AddText(CheckText)
                        .AddCondition(EndedCondition.Name).AddText("."));
                    return;
                }
            }

            if (BattleCondition.Listed(EndedCondition.Flag, ConditionRules.InteractionLowersValueFlag) && EndedCondition.Value > 1)
            {
                EndedCondition.Value--;
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText("'s ").AddCondition(EndedCondition.Name).AddText(" goes down to ").AddNumber(EndedCondition.Value).AddText("."));
                return;
            }

            EndedCondition.InteractionsToEnd--;
            if (EndedCondition.InteractionsToEnd <= 0)
            {
                Target.Combat.EndCondition(EndedCondition);
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" ends ").AddCondition(EndedCondition.Name).AddText("."));
                ActAfterwards(Fight, Target, EndedCondition.OriginSpell);
            }
            else
            {
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" works at ending ").AddCondition(EndedCondition.Name).AddText(": ")
                    .AddNumber(EndedCondition.InteractionsToEnd).AddText(" more to go."));
            }
        }
    }
}
