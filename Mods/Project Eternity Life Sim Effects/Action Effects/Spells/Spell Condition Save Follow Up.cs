using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures a spell reaches each save against a condition that affects them, and put it aside for a time on a success, as one that cold water wakes.
    public sealed class SpellConditionSaveFollowUp : SpellFollowUp
    {
        private const int UnknownSourceDifficulty = 15;

        private readonly string ConditionNames;
        private readonly string TraitPath;
        private readonly string SaveName;
        private readonly int CircumstanceBonus;
        private readonly int TurnEnds;

        public SpellConditionSaveFollowUp(string ConditionNames, string TraitPath, string SaveName, int CircumstanceBonus, int TurnEnds)
        {
            this.ConditionNames = ConditionNames;
            this.TraitPath = TraitPath;
            this.SaveName = SaveName;
            this.CircumstanceBonus = CircumstanceBonus;
            this.TurnEnds = TurnEnds;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                ActiveCondition HeldCondition = GetCondition(ReachedCreature);
                if (HeldCondition != null)
                {
                    SaveAgainst(Fight, ReachedCreature, HeldCondition);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        private void SaveAgainst(Skirmish Fight, PlayerCharacter SavingCreature, ActiveCondition HeldCondition)
        {
            int Modifier = SavingCreature.Combat.GetSaveModifier(SaveName, 0) + CircumstanceBonus;
            StrikeDegree Degree = SavingCreature.Combat.GetSaveResult(SaveName, RandomHelper.Next(20) + 1, Modifier, 0, GetDifficulty(HeldCondition)).Degree;
            CombatLogLine SaveLine = new CombatLogLine().AddCombatant(SavingCreature).AddText(" rolled ").AddAction(SaveName).AddText(" against ").AddCondition(HeldCondition.Name);
            SaveLine.AddText(": ").AddDegree(Degree).AddText(".");
            Fight.ReportOutcome(SaveLine);
            if (Degree >= StrikeDegree.Success)
            {
                SavingCreature.Combat.PutConditionAside(HeldCondition.Name, TurnEnds);
            }
        }

        private ActiveCondition GetCondition(PlayerCharacter SufferingCreature)
        {
            foreach (string ConditionName in ConditionNames.Split('|'))
            {
                ActiveCondition NamedCondition = SufferingCreature.Combat.FindCondition(ConditionName);
                if (NamedCondition != null)
                {
                    return NamedCondition;
                }
            }

            if (TraitPath.Length == 0)
            {
                return null;
            }

            foreach (ActiveCondition HeldCondition in SufferingCreature.Combat.Conditions)
            {
                bool IsFromFoe = HeldCondition.OriginCreature != null && HeldCondition.OriginCreature != SufferingCreature;
                if (IsFromFoe && HeldCondition.OriginSpell != null && HeldCondition.OriginSpell.CastSpell.HasTrait(TraitPath))
                {
                    return HeldCondition;
                }
            }

            return null;
        }

        // The DC of what gave the condition: the one its bearer saves against to end it, that of its spell, or the usual one for the level of the creature it comes from.
        private static int GetDifficulty(ActiveCondition HeldCondition)
        {
            if (HeldCondition.RecoveryDifficulty > 0)
            {
                return HeldCondition.RecoveryDifficulty;
            }

            if (HeldCondition.OriginSpell != null && HeldCondition.OriginSpell.DifficultyClass > 0)
            {
                return HeldCondition.OriginSpell.DifficultyClass;
            }

            if (HeldCondition.OriginCreature != null)
            {
                return CounteractRules.GetLevelDifficulty(HeldCondition.OriginCreature.Level);
            }

            return UnknownSourceDifficulty;
        }
    }
}
