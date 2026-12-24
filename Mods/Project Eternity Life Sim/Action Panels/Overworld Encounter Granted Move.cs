using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moves a spell or a reaction lets the character make without their cost, or to stay. With only one that goes somewhere, its destination is asked at once.
    public sealed class ActionPanelOverworldEncounterGrantedMove : OverworldEncounterMenu
    {
        private readonly GrantedMove Move;

        public ActionPanelOverworldEncounterGrantedMove(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, GrantedMove Move)
            : base("OverworldEncounterGrantedMove", Owner, MapManager, Panels, Encounter, Move.Mover)
        {
            this.Move = Move;
        }

        public override void OnSelect()
        {
            ClearChoices();
            if (Move.HasStarted())
            {
                return;
            }

            List<GrantedMoveRules.Moves> ListPossibleMove = GrantedMoveStart.GetPossibleMoves(Encounter, Move);
            if (ListPossibleMove.Count == 1 && ListPossibleMove[0] != GrantedMoveRules.Moves.Stand)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterGrantedDestination(Owner, MapManager, ListActionMenuChoice, Encounter, Move, ListPossibleMove[0], false));
                RemoveFromPanelList(this);
                return;
            }

            foreach (GrantedMoveRules.Moves PossibleMove in ListPossibleMove)
            {
                if (PossibleMove == GrantedMoveRules.Moves.Stand)
                {
                    AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterGrantedAnswer(Owner, MapManager, ListActionMenuChoice, Encounter, Move, true));
                }
                else
                {
                    AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterGrantedDestination(Owner, MapManager, ListActionMenuChoice, Encounter, Move, PossibleMove, true));
                }
            }

            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterGrantedAnswer(Owner, MapManager, ListActionMenuChoice, Encounter, Move, false));
            KeepCursorReadable();
        }

        public override void DoUpdate(GameTime Time)
        {
            if (Encounter.GrantedMoves.GetCurrent() != Move)
            {
                RemoveFromPanelList(this);
            }
            else if (!Move.HasStarted())
            {
                if (Owner.CancelPressed())
                {
                    Encounter.GrantedMoves.Decline(Character);
                    RemoveFromPanelList(this);
                }
                else
                {
                    NavigateThroughShownChoices();
                    ConfirmShownChoice();
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Move.SourceName, new Vector2(40, 48), Color.LightGray);
            if (!Move.HasStarted())
            {
                DrawShownChoices(g);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterGrantedMove(Owner, MapManager, ListActionMenuChoice, Encounter, Move);
        }
    }

    // The line of the list that stands the character up, or keeps it where it is.
    public sealed class ActionPanelOverworldEncounterGrantedAnswer : OverworldEncounterPanel
    {
        private readonly GrantedMove Move;
        private readonly bool Stands;

        public ActionPanelOverworldEncounterGrantedAnswer(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, GrantedMove Move, bool Stands)
            : base("OverworldEncounterGrantedAnswer", Owner, MapManager, Panels, Encounter, Move.Mover)
        {
            this.Move = Move;
            this.Stands = Stands;
        }

        public override void OnSelect()
        {
            if (Stands)
            {
                Encounter.GrantedMoves.Choose(Character, GrantedMoveRules.Moves.Stand, Character.Position);
            }
            else
            {
                Encounter.GrantedMoves.Decline(Character);
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime Time)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterGrantedAnswer(Owner, MapManager, ListActionMenuChoice, Encounter, Move, Stands);
        }

        public override string ToString()
        {
            if (Stands)
            {
                return "Stand";
            }

            return "Stop here";
        }
    }
}
