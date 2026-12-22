using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ShrineResultPanel : ActionPanelSpellChoice
    {
        // Long enough for the other players to read the result of a computer player's event.
        private const double AIReadingSeconds = 2;

        private readonly int ActivePlayerIndex;
        private readonly List<ShrineResult> ListResult;
        private readonly int ResultIndex;
        private readonly int RecipientController;
        private int RumbleStep = BoardRumble.EndStep;
        private double RumbleSeconds;

        public ShrineResultPanel(SorcererStreetMap Map, int ActivePlayerIndex, List<ShrineResult> ListResult, int ResultIndex)
            : base(Map, Map.ListPlayer[ActivePlayerIndex], string.Empty, 1, false, AIReadingSeconds)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ListResult = ListResult;
            this.ResultIndex = ResultIndex;
            RecipientController = ListResult[ResultIndex].Recipient.GetLocalControllerIndex();
            _ActiveInputManager = Map.ListPlayer[ActivePlayerIndex].InputManager;
        }

        public override void OnSelect()
        {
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

        public override void Draw(CustomSpriteBatch g)
        {
            ListResult[ResultIndex].Message.Draw(g, Map.fntMenuText);
        }

        protected override ActionPanel Copy()
        {
            return new ShrineResultPanel(Map, ActivePlayerIndex, ListResult, ResultIndex);
        }
    }
}
