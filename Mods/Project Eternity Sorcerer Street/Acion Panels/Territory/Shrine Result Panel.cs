using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ShrineResultPanel : ActionPanelSpellChoice
    {
        private readonly int ActivePlayerIndex;
        private readonly List<ShrineResult> ListResult;
        private readonly int ResultIndex;
        private readonly int RecipientController;
        private readonly string Message;
        private readonly ActionPanelSorcererStreet NextPanel;
        private int RumbleStep = BoardRumble.EndStep;
        private double RumbleSeconds;

        public ShrineResultPanel(SorcererStreetMap Map, int ActivePlayerIndex, List<ShrineResult> ListResult, int ResultIndex)
            : base(Map, Map.ListPlayer[ActivePlayerIndex], ListResult[ResultIndex].Message, 1, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ListResult = ListResult;
            this.ResultIndex = ResultIndex;
            RecipientController = ListResult[ResultIndex].Recipient.GetLocalControllerIndex();
            _ActiveInputManager = Map.ListPlayer[ActivePlayerIndex].InputManager;
        }

        public ShrineResultPanel(SorcererStreetMap Map, int ActivePlayerIndex, string Message, ActionPanelSorcererStreet NextPanel)
            : base(Map, Map.ListPlayer[ActivePlayerIndex], Message, 1, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.Message = Message;
            this.NextPanel = NextPanel;
            _ActiveInputManager = Map.ListPlayer[ActivePlayerIndex].InputManager;
        }

        public override void OnSelect()
        {
            if (NextPanel != null)
            {
                return;
            }

            if (RecipientController >= 0)
            {
                RumbleStep = 0;
                BoardRumble.SetController(RecipientController, RumbleStep);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (RumbleStep < BoardRumble.EndStep)
            {
                RumbleSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                int Step = BoardRumble.GetStep(RumbleSeconds);
                if (Step != RumbleStep)
                {
                    RumbleStep = Step;
                    BoardRumble.SetController(RecipientController, RumbleStep);
                }
                if (RumbleStep < BoardRumble.EndStep)
                {
                    return;
                }
            }
            base.DoUpdate(gameTime);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return "Continue";
        }

        protected override void Choose(int ChoiceIndex)
        {
            if (RumbleStep < BoardRumble.EndStep)
            {
                BoardRumble.SetController(RecipientController, BoardRumble.EndStep);
            }

            if (NextPanel != null)
            {
                AddToPanelListAndSelect(NextPanel);
                return;
            }

            int NextResultIndex = ResultIndex + 1;
            if (NextResultIndex < ListResult.Count)
            {
                AddToPanelListAndSelect(new ShrineResultPanel(Map, ActivePlayerIndex, ListResult, NextResultIndex));
                return;
            }

            if (Map.HasPendingArrival)
            {
                AddToPanelListAndSelect(ActionPanelSpellLanding.CreateArrival(Map));
            }
            else if (!ListActionMenuChoice.HasMainPanel)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        protected override ActionPanel Copy()
        {
            if (NextPanel != null)
            {
                return new ShrineResultPanel(Map, ActivePlayerIndex, Message, NextPanel);
            }

            return new ShrineResultPanel(Map, ActivePlayerIndex, ListResult, ResultIndex);
        }
    }
}
