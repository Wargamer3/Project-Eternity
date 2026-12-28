using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell its user Sustains, once the action is spent: it takes the choice made for this Sustain, its zone moves where its user chooses (EncounterZoneMove), its blocks move, its skills act again, creatures do
    /// what it has them do (SpellFollowUp), the moves that are part of the Sustain are made, and it ends when that was its last Sustain.
    /// </summary>
    public sealed class EncounterSustain : EncounterSequence
    {
        public enum Stages { TakeOrder, MoveZone, ActAgain, WaitForStartedSequences, PlayFollowUps, MakeMoves }

        private readonly OverworldEncounter Encounter;
        private readonly ActiveSpell SustainedSpell;
        private readonly SustainOrder Order;
        private readonly List<EncounterSequence> ListStartedSequence;
        // Null for a spell whose zone stays.
        private EncounterZoneMove ZoneMove;
        private EncounterOrderedSequences FollowUps;
        private EncounterGrantedMoves Moves;
        private Stages Stage;

        public EncounterSustain(OverworldEncounter Encounter, ActiveSpell SustainedSpell, SustainOrder Order)
        {
            this.Encounter = Encounter;
            this.SustainedSpell = SustainedSpell;
            this.Order = Order;
            ListStartedSequence = new List<EncounterSequence>();
            Stage = Stages.TakeOrder;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.TakeOrder)
            {
                if (Order.Choice.Length > 0)
                {
                    SustainedSpell.TakeSustainChoice(Order.Choice);
                }

                Encounter.Fight.Report(new CombatLogLine().AddCombatant(SustainedSpell.SpellUser).AddText(" " + SustainedSpell.Sustain()));
                if (SustainedSpell.SustainRules.MovesZone(Order.Choice) && SustainedSpell.ListZone.Count > 0)
                {
                    ZoneMove = new EncounterZoneMove(Encounter.Fight, SustainedSpell);
                }

                Stage = Stages.MoveZone;
            }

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

            if (Stage == Stages.WaitForStartedSequences)
            {
                foreach (EncounterSequence StartedSequence in ListStartedSequence)
                {
                    if (!StartedSequence.IsComplete)
                    {
                        return;
                    }
                }

                FollowUps = SustainedSpell.SourceCastableSpell.CreateSustainFollowUps(Encounter.Fight, SustainedSpell, Order);
                Stage = Stages.PlayFollowUps;
            }

            if (Stage == Stages.PlayFollowUps)
            {
                FollowUps.PlayStages();
                if (!FollowUps.IsComplete)
                {
                    return;
                }

                Moves = SustainedSpell.SourceCastableSpell.CreateSustainMoves(SustainedSpell, Order);
                Stage = Stages.MakeMoves;
            }

            Moves.PlayStages();
            if (!Moves.IsComplete)
            {
                return;
            }

            Moves.EndFlights();
            Encounter.FinishSustain(SustainedSpell, Order);
            Moves.EndSpellWithoutNeededMove(SustainedSpell);
            if (SustainedSpell.EndsAfterMoves)
            {
                SustainedSpell.SpellUser.ActiveSpells.EndSpell(SustainedSpell);
            }

            IsComplete = true;
        }
    }
}
