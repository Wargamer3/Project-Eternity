using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The beings the creature called and whose time is up depart, one after the other, as its turn ends: each moves, takes its last actions, then its spell ends and it is
    /// gone.
    /// </summary>
    public sealed class EncounterIncarnateDeparture : EncounterSequence
    {
        public enum Stages { StartDeparture, Move, TakeActions }

        private readonly Skirmish Fight;
        private readonly List<ActiveSpell> ListCallingSpell;
        private int DepartureIndex;
        private EncounterGrantedMoves DepartureMove;
        private EncounterIncarnateActions DepartureActions;
        private Stages Stage;

        public EncounterIncarnateDeparture(Skirmish Fight, PlayerCharacter SpellUser)
        {
            this.Fight = Fight;
            ListCallingSpell = SpellUser.ActiveSpells.GetDepartingSpells();
            Stage = Stages.StartDeparture;
        }

        public override void PlayStages()
        {
            while (DepartureIndex < ListCallingSpell.Count)
            {
                ActiveSpell CallingSpell = ListCallingSpell[DepartureIndex];
                if (CallingSpell.SpellUser.ActiveSpells.IsLasting(CallingSpell) && !PlayDeparture(CallingSpell))
                {
                    return;
                }

                CallingSpell.SpellUser.ActiveSpells.EndSpell(CallingSpell);
                DepartureIndex++;
                Stage = Stages.StartDeparture;
            }

            IsComplete = true;
        }

        // False while the being moves or acts.
        private bool PlayDeparture(ActiveSpell CallingSpell)
        {
            IncarnateBeing Being = CallingSpell.Being;
            if (Stage == Stages.StartDeparture)
            {
                Being.HasStartedDeparture = true;
                Being.TakePhysicalBody();
                List<GrantedMove> ListMove = new List<GrantedMove>();
                if (Being.Rules.SpeedFeet > 0 && !Being.Rules.ReturnsToSpellUser)
                {
                    ListMove.Add(new GrantedMove(Being.Body, CallingSpell, null, null, null, null, Being.CreateMoveRules()));
                }

                DepartureMove = new EncounterGrantedMoves(CallingSpell.SpellUser.Combat.CombatEncounter, ListMove);
                Stage = Stages.Move;
            }

            if (Stage == Stages.Move)
            {
                DepartureMove.PlayStages();
                if (!DepartureMove.IsComplete)
                {
                    return false;
                }

                PlayerCharacter Starter = Being.Body;
                if (Being.Rules.ReturnsToSpellUser)
                {
                    Starter = CallingSpell.SpellUser;
                }

                DepartureActions = new EncounterIncarnateActions(Fight, CallingSpell, Being.Rules.ListDeparturePath, Starter, Being.Rules.RunsAlongLines);
                Stage = Stages.TakeActions;
            }

            DepartureActions.PlayStages();
            return DepartureActions.IsComplete;
        }
    }
}
