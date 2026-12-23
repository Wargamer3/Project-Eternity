using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelDrawAnyCardPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "DrawAnyCard";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private EditBookCardListFilterScreen CardSelectionScreen;

        public ActionPanelDrawAnyCardPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelDrawAnyCardPhase(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            CardBook AllCardsBook = CardBook.LoadAllCardsBook();
            CardSelectionScreen = new EditBookCardListFilterScreen(AllCardsBook, new CardFolderGrid(Map.Content), BookCollectionScreen.Filters.Spells, null, false,
                Map.Params.DicUnitType, Map.Params.DicRequirement, Map.Params.DicEffect, Map.Params.DicAutomaticSkillTarget, Map.Params.DicManualSkillTarget);

            CardSelectionScreen.DicUnitType = SorcererStreetBattleParams.DicParams[string.Empty].DicUnitType;
            CardSelectionScreen.DicRequirement = SorcererStreetBattleParams.DicParams[string.Empty].DicRequirement;
            CardSelectionScreen.DicEffect = SorcererStreetBattleParams.DicParams[string.Empty].DicEffect;
            CardSelectionScreen.DicAutomaticSkillTarget = SorcererStreetBattleParams.DicParams[string.Empty].DicAutomaticSkillTarget;
            CardSelectionScreen.DicManualSkillTarget = SorcererStreetBattleParams.DicParams[string.Empty].DicManualSkillTarget;

            Map.PushScreen(CardSelectionScreen);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (CardSelectionScreen == null || (CardSelectionScreen.ListSelectedCard != null && CardSelectionScreen.ListSelectedCard.Count == 0))
            {
                return;
            }

            if (CardSelectionScreen.ListSelectedCard != null)
            {
                foreach (Card ActiveCard in CardSelectionScreen.ListSelectedCard)
                {
                    ActiveCard.LoadCardAssets(Map.Content);
                    ActivePlayer.ListCardInHand.Add(ActiveCard);
                }

                if (ActivePlayer.ListCardInHand.Count > 6)
                {
                    AddToPanelListAndSelect(new ActionPanelDiscardCardPhase(Map, ActivePlayerIndex, 6));
                }
            }

            CardSelectionScreen = null;
            RemoveFromPanelList(this);
        }

        public override void UpdatePassive(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];

        }

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);

        }

        public override byte[] DoWriteUpdate()
        {
            return new byte[] {  };
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDrawAnyCardPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override string ToString()
        {
            return "Add any cards to your hand.";
        }
    }
}
