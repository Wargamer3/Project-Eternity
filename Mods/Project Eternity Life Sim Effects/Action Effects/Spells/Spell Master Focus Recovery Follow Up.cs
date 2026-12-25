using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The master of the companion that used the action regains Focus Points once it took effect. When: the result one of the reached creatures needs, or Always.
    public sealed class SpellMasterFocusRecoveryFollowUp : SpellFollowUp
    {
        private readonly int Points;
        private readonly string When;

        public SpellMasterFocusRecoveryFollowUp(int Points, string When)
        {
            this.Points = Points;
            this.When = When;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter Recipient = LastingSpell.SpellUser.Combat.Owner;

            bool HasResult = When == "Always";
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                HasResult |= LastingSpell.HasSaveResult(ReachedCreature, When);
            }

            if (HasResult && Recipient.Combat.Focus.HasPointToRecover())
            {
                Recipient.Combat.Focus.RecoverPoints(Points);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Recipient).AddText(" regains ").AddNumber(Points).AddText(" Focus Points."));
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
