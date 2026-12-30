using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user saves again against an effect of a foe that lasts on it, once for each effect. A better result takes the place of the first one: the conditions of that
    // result are the ones it has from now on, and the effect ends for it when it doesn't last at that result.
    public sealed class SpellRepeatedSaveFollowUp : SpellFollowUp
    {
        private readonly string Save;
        private readonly string TraitPaths;

        public SpellRepeatedSaveFollowUp(string Save, string TraitPaths)
        {
            this.Save = Save;
            this.TraitPaths = TraitPaths;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter Creature = SpellCastContext.LastingSpell.SpellUser;
            ActiveSpell HarmfulSpell = GetStrongestEffect(Fight, Creature);
            if (HarmfulSpell == null)
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("There is nothing ").AddCombatant(Creature).AddText(" can save against again."));
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            HarmfulSpell.NoteRepeatedSave(Creature);
            StrikeDegree FirstDegree = StrikeDegree.Failure;
            if (HarmfulSpell.RemembersSaveDegree(Creature))
            {
                FirstDegree = HarmfulSpell.GetSaveDegree(Creature);
            }

            int Natural = FightRoll.RollCheckNatural(Creature, Save, RandomHelper.Next(20) + 1);
            StrikeDegree NewDegree = PracticeMath.Degree(Natural, Creature.Combat.GetSaveModifier(Save, 0), 0, HarmfulSpell.DifficultyClass);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" rolled ").AddAction(Save).AddText(" against ").AddAction(HarmfulSpell.CastSpell.Name).AddText(" again: ")
                .AddDegree(NewDegree).AddText("."));
            if (NewDegree > FirstDegree)
            {
                HarmfulSpell.SourceCastableSpell.ReplaceSaveResult(Fight, HarmfulSpell, Creature, NewDegree);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // Null when none lasts on it that asks for that save, has one of the traits and wasn't saved against again yet.
        private ActiveSpell GetStrongestEffect(Skirmish Fight, PlayerCharacter Creature)
        {
            ActiveSpell StrongestSpell = null;
            foreach (ActiveSpell HarmfulSpell in Creature.ActiveSpells.GetHarmfulSpells(Fight))
            {
                bool IsAllowed = HarmfulSpell.CastSpell.Defense.ToString() == Save && HasTrait(HarmfulSpell) && !HarmfulSpell.WasSaveRepeated(Creature);
                if (IsAllowed && (StrongestSpell == null || HarmfulSpell.CastRank > StrongestSpell.CastRank))
                {
                    StrongestSpell = HarmfulSpell;
                }
            }

            return StrongestSpell;
        }

        private bool HasTrait(ActiveSpell HarmfulSpell)
        {
            if (TraitPaths.Length == 0)
            {
                return true;
            }

            foreach (string TraitPath in TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (HarmfulSpell.CastSpell.HasTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
