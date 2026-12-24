using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell gives for a time on the degree of a result: bonuses and penalties, temporary Hit Points, and the marks its own skills read later. The saves it has the
    // creature attempt at once to recover from a condition come with them.
    public sealed class SpellTimedOutcome
    {
        public readonly List<SpellTimedModifier> ListModifier;
        public readonly List<SpellTimedHitPoints> ListHitPoints;
        public readonly List<SpellCreatureMark> ListMark;
        public readonly List<SpellConditionRecovery> ListConditionRecovery;
        public readonly List<SpellCastShare> ListCastShare;

        public SpellTimedOutcome()
        {
            ListModifier = new List<SpellTimedModifier>();
            ListHitPoints = new List<SpellTimedHitPoints>();
            ListMark = new List<SpellCreatureMark>();
            ListConditionRecovery = new List<SpellConditionRecovery>();
            ListCastShare = new List<SpellCastShare>();
        }

        public void Clear()
        {
            ListModifier.Clear();
            ListHitPoints.Clear();
            ListMark.Clear();
            ListConditionRecovery.Clear();
            ListCastShare.Clear();
        }

        public bool GivesSomething()
        {
            return ListModifier.Count > 0 || ListHitPoints.Count > 0 || ListMark.Count > 0 || ListConditionRecovery.Count > 0 || ListCastShare.Count > 0;
        }

        public void AddRules(SpellTimedOutcome SourceOutcome)
        {
            ListModifier.AddRange(SourceOutcome.ListModifier);
            ListHitPoints.AddRange(SourceOutcome.ListHitPoints);
            ListMark.AddRange(SourceOutcome.ListMark);
            ListConditionRecovery.AddRange(SourceOutcome.ListConditionRecovery);
            ListCastShare.AddRange(SourceOutcome.ListCastShare);
        }

        // The last share of the same casts replaces the others, as one with more allies.
        public void SetCastShare(SpellCastShare AddedShare)
        {
            for (int S = ListCastShare.Count - 1; S >= 0; S--)
            {
                if (ListCastShare[S].SpellPath == AddedShare.SpellPath)
                {
                    ListCastShare.RemoveAt(S);
                }
            }

            ListCastShare.Add(AddedShare);
        }

        // What the spell shares of its own cast. Null for one that isn't shared as it is cast.
        public SpellCastShare GetShareOf(Spell CastSpell)
        {
            foreach (SpellCastShare GivenShare in ListCastShare)
            {
                if (GivenShare.IsOf(CastSpell))
                {
                    return GivenShare;
                }
            }

            return null;
        }

        // Gives what the degree of the creature's result says, to it or to the spell user.
        public void Apply(ActiveSpell SourceSpell, PlayerCharacter Creature, StrikeDegree Degree, Skirmish Fight)
        {
            PlayerCharacter SpellUser = SourceSpell.SpellUser;
            foreach (SpellConditionRecovery GivenRecovery in ListConditionRecovery)
            {
                GivenRecovery.Attempt(Creature, Fight);
            }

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

            foreach (SpellCastShare GivenShare in ListCastShare)
            {
                if (GivenShare.IsGivenAt(Degree) && Creature != SpellUser && Fight.Relations.IsAllied(SpellUser, Creature))
                {
                    ActiveSpell EndingSpell = GetEndingSpell(SourceSpell, GivenShare.ClockEnd == SpellClock.ClockEnds.SpellEnd);
                    Creature.ActiveSpells.AddCastShare(new CastShare(SpellUser, GivenShare.SpellPath, GivenShare.TraitPaths, EndingSpell, GivenShare.StartClock(Creature, SpellUser, Fight)));
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" shares it with ").AddCombatant(Creature).AddText("."));
                }
            }

            foreach (SpellCreatureMark GivenMark in ListMark)
            {
                if (!GivenMark.IsGivenAt(Degree))
                {
                    continue;
                }

                PlayerCharacter Bearer = GivenMark.GetMarkedCreature(SpellUser, Creature);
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
