using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reached recovers a slot it spent today, its strongest one up to a rank, and Focus Points as if it Refocused.
    public sealed class SpellSlotGiftFollowUp : SpellFollowUp
    {
        private readonly int MaximumRank;
        private readonly bool Refocuses;

        public SpellSlotGiftFollowUp(int MaximumRank, bool Refocuses)
        {
            this.MaximumRank = MaximumRank;
            this.Refocuses = Refocuses;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                CharacterCombat Combat = ReachedCreature.Combat;
                List<string> ListSpentName = Combat.GetSpentSlotNames(Math.Min(MaximumRank, Combat.GetHighestDailySpellSlotRank()));
                if (ListSpentName.Count > 0)
                {
                    Combat.RecoverSpellSlot(ListSpentName[0]);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(ReachedCreature).AddText(" recovers ").AddAction(ListSpentName[0]).AddText("."));
                }

                int RecoveredPoints = 0;
                if (Refocuses)
                {
                    RecoveredPoints = Combat.Focus.Refocus();
                }

                if (RecoveredPoints > 0)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(ReachedCreature).AddText(" regains ").AddNumber(RecoveredPoints).AddText(" Focus Point(s)."));
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // Worth about a blow of its weapon, for a friend that has something to recover.
        public override int GetAIHelp(PlayerCharacter Friend)
        {
            int HighestRank = Math.Min(MaximumRank, Friend.Combat.GetHighestDailySpellSlotRank());
            return Friend.Combat.GetSpentSlotNames(HighestRank).Count * HighestRank;
        }
    }
}
