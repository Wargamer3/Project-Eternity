using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell gives for a time on the degree of a result: bonuses and penalties, temporary Hit Points, and the marks its own skills read later.
    public sealed class SpellTimedOutcome
    {
        public readonly List<SpellTimedModifier> ListModifier;
        public readonly List<SpellTimedHitPoints> ListHitPoints;
        public readonly List<SpellCreatureMark> ListMark;

        public SpellTimedOutcome()
        {
            ListModifier = new List<SpellTimedModifier>();
            ListHitPoints = new List<SpellTimedHitPoints>();
            ListMark = new List<SpellCreatureMark>();
        }

        public void Clear()
        {
            ListModifier.Clear();
            ListHitPoints.Clear();
            ListMark.Clear();
        }

        public bool GivesSomething()
        {
            return ListModifier.Count > 0 || ListHitPoints.Count > 0 || ListMark.Count > 0;
        }

        public void AddRules(SpellTimedOutcome SourceOutcome)
        {
            ListModifier.AddRange(SourceOutcome.ListModifier);
            ListHitPoints.AddRange(SourceOutcome.ListHitPoints);
            ListMark.AddRange(SourceOutcome.ListMark);
        }

        // Gives what the degree of the creature's result says, to it or to the spell user.
        public void Apply(ActiveSpell SourceSpell, PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            PlayerCharacter SpellUser = SourceSpell.SpellUser;
            foreach (SpellTimedModifier GivenModifier in ListModifier)
            {
                if (GivenModifier.IsGivenAt(Degree))
                {
                    GiveModifier(GivenModifier, SourceSpell, Creature, Fight);
                }
            }

            foreach (SpellTimedHitPoints GivenHitPoints in ListHitPoints)
            {
                PlayerCharacter Bearer = GivenHitPoints.GetBearer(SpellUser, Creature);
                if (GivenHitPoints.IsGivenAt(Degree) && GivenHitPoints.Amount > Bearer.Combat.TempHP)
                {
                    Bearer.ActiveSpells.AddTimedHitPoints(new TimedHitPoints(GivenHitPoints.Amount, GetEndingSpell(SourceSpell, GivenHitPoints.EndsWithSpell),
                        GivenHitPoints.StartClock(Bearer, SpellUser, Fight)));
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Bearer).AddText(" gains ").AddNumber(GivenHitPoints.Amount).AddText(" temporary Hit Points."));
                }
            }

            foreach (SpellCreatureMark GivenMark in ListMark)
            {
                if (!GivenMark.IsGivenAt(Degree))
                {
                    continue;
                }

                PlayerCharacter Bearer = GivenMark.GetBearer(SpellUser, Creature);
                SourceSpell.RemoveMark(Bearer, GivenMark.MarkName);
                if (!GivenMark.Removes)
                {
                    SourceSpell.AddMark(new CreatureMark(Bearer, GivenMark.MarkName, GivenMark.StartClock(Bearer, SpellUser, Fight), GivenMark.BarsAttacks));
                }
            }
        }

        private static void GiveModifier(SpellTimedModifier GivenModifier, ActiveSpell SourceSpell, PlayerCharacter Creature, Skirmish Fight)
        {
            PlayerCharacter Bearer = GivenModifier.GetBearer(SourceSpell.SpellUser, Creature);
            PlayerCharacter Opponent = null;
            if (GivenModifier.OnlyAgainstCreature)
            {
                Opponent = Creature;
            }

            ActiveSpellModifier Modifier = GivenModifier.Modifier;
            Bearer.ActiveSpells.AddTimedModifier(new TimedModifier(Modifier, Opponent, GetEndingSpell(SourceSpell, GivenModifier.EndsWithSpell),
                GivenModifier.StartClock(Bearer, SourceSpell.SpellUser, Fight)));
            CombatLogLine ModifierLine = new CombatLogLine().AddCombatant(Bearer).AddText(" takes ").AddNumber(Modifier.Value).AddText(" " + Modifier.Kind.ToLowerInvariant() + " to " + Modifier.Rolls.Replace(",", ", "));
            if (Opponent != null)
            {
                ModifierLine.AddText(" against ").AddCombatant(Opponent);
            }

            Fight.ReportOutcome(ModifierLine.AddText(" from ").AddAction(SourceSpell.CastSpell.Name).AddText("."));
        }

        private static ActiveSpell GetEndingSpell(ActiveSpell SourceSpell, bool EndsWithSpell)
        {
            if (EndsWithSpell)
            {
                return SourceSpell;
            }

            return null;
        }
    }
}
