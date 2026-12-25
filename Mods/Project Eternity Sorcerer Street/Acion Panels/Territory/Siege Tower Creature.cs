using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Choice of the creature sent to a land by a siege tower.
    /// </summary>
    public sealed class ActionPanelSiegeTowerCreature : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "Siege Tower Creature";
        private const string EndCardText = "Return";

        private readonly TerrainSorcererStreet Target;
        private readonly int AIHandIndex;

        public ActionPanelSiegeTowerCreature(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet Target, int AIHandIndex)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, CreatureCard.CreatureCardType, EndCardText)
        {
            this.Target = Target;
            this.AIHandIndex = AIHandIndex;
            DrawDrawInfo = true;
        }

        protected override void ChooseCardForAI()
        {
            PlayerAICardToUseIndex = AIHandIndex;
        }

        protected override bool CanSelectCard(Card HandCard, out bool InsufficientGold)
        {
            CreatureCard HandCreature = ActivePlayer.GetCreatureInHand(ActivePlayer.ListCardInHand.IndexOf(HandCard));
            return ActionPanelCreatureSummon.CanSummonCreature(Map, ActivePlayer, HandCreature, Target, out InsufficientGold);
        }

        public override void OnCardSelected(Card CardSelected)
        {
            CreatureCard SelectedCreature = ActivePlayer.GetCreatureInHand(ActivePlayer.ListCardInHand.IndexOf(CardSelected));
            if (Target.DefendingCreature == null)
            {
                AddToPanelListAndSelect(new ActionPanelConfirmCreatureSummon(Map, ActivePlayerIndex, SelectedCreature, Target));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelConfirmCreatureSummonBattle(Map, ActivePlayerIndex, SelectedCreature, Target));
            }
        }

        public override void OnEndCardSelected()
        {
            RemoveFromPanelList(this);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSiegeTowerCreature(Map, ActivePlayerIndex, Target, AIHandIndex);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Creature Selection");
        }
    }
}
