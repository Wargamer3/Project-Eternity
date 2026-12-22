using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell its user Sustains, once the action is spent: its zone moves where its user chooses (EncounterZoneMove), its blocks move, its skills act again, and it
    /// ends when that was its last Sustain.
    /// </summary>
    public sealed class EncounterSustain : EncounterSequence
    {
        public enum Stages { MoveZone, ActAgain, WaitForStartedSequences }

        private readonly OverworldEncounter Encounter;
        private readonly ActiveSpell SustainedSpell;
        private readonly SustainOrder Order;
        private readonly List<EncounterSequence> ListStartedSequence;
        // Null for a spell whose zone stays.
        private readonly EncounterZoneMove ZoneMove;
        private Stages Stage;

        public EncounterSustain(OverworldEncounter Encounter, ActiveSpell SustainedSpell, SustainOrder Order)
        {
            this.Encounter = Encounter;
            this.SustainedSpell = SustainedSpell;
            this.Order = Order;
            ListStartedSequence = new List<EncounterSequence>();
            if (SustainedSpell.SustainRules.ZoneMoveFeet > 0 && SustainedSpell.ListZone.Count > 0)
            {
                ZoneMove = new EncounterZoneMove(Encounter.Fight, SustainedSpell);
            }

            Stage = Stages.MoveZone;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.MoveZone)
            {
                if (ZoneMove != null)
                {
                    ZoneMove.PlayStages();
                    if (!ZoneMove.IsComplete)
                    {
                        return;
                    }
                }

                Stage = Stages.ActAgain;
            }

            if (Stage == Stages.ActAgain)
            {
                foreach (BlockMove OrderedMove in Order.ListBlockMove)
                {
                    BlockBarrierRules.MoveBlock(Encounter.Fight, SustainedSpell.ListBarrier[0], OrderedMove);
                }

                if (SustainedSpell.RepeatsOnSustain && SustainedSpell.SpellUser.ActiveSpells.IsLasting(SustainedSpell))
                {
                    SustainedSpell.SourceCastableSpell.RepeatOnSustain(Encounter.Fight, SustainedSpell, Order, ListStartedSequence);
                }

                Stage = Stages.WaitForStartedSequences;
            }

            foreach (EncounterSequence StartedSequence in ListStartedSequence)
            {
                if (!StartedSequence.IsComplete)
                {
                    return;
                }
            }

            Encounter.FinishSustain(SustainedSpell, Order);
            IsComplete = true;
        }
    }
}
