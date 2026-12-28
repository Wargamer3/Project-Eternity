using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user has a few actions for itself alone, as one that takes its time between the moment it vanishes and the moment it comes back.
    public sealed class SpellSolitaryActionsFollowUp : SpellFollowUp
    {
        private readonly int Actions;
        private readonly string CapabilityPaths;

        public SpellSolitaryActionsFollowUp(int Actions, string CapabilityPaths)
        {
            this.Actions = Actions;
            this.CapabilityPaths = CapabilityPaths;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            SpellUser.Combat.ActionsLeft = Actions;
            SpellUser.Combat.HasOnlySolitaryActions = true;
            SpellUser.Combat.SetSolitaryCapabilityPath.Clear();
            foreach (string CapabilityPath in CapabilityPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                SpellUser.Combat.SetSolitaryCapabilityPath.Add(CapabilityPath);
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" has " + Actions + " actions to itself."));
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
