using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A spell cast for free from another player's hand.
    /// </summary>
    public sealed class BorrowedSpellSource : SpellSource
    {
        private readonly Player SpellUser;
        private readonly Player CardOwner;
        private readonly SpellCard BorrowedSpell;

        public override Vector3 Origin
        {
            get
            {
                return SpellUser.GamePiece.Position;
            }
        }

        public override SpellAnimationSettings AnimationSettings
        {
            get
            {
                return BorrowedSpell.AnimationSettings;
            }
        }

        public override bool AllowsAnotherCast
        {
            get
            {
                return BorrowedSpell.Doublecast;
            }
        }

        public BorrowedSpellSource(Player SpellUser, Player CardOwner, SpellCard BorrowedSpell)
        {
            this.SpellUser = SpellUser;
            this.CardOwner = CardOwner;
            this.BorrowedSpell = BorrowedSpell;
        }

        public override int GetCastingCost(SorcererStreetMap Map)
        {
            return 0;
        }

        public override bool CanPayCosts(SorcererStreetMap Map, Card[] ArrayCardToDiscard)
        {
            return CardOwner.ListCardInHand.Contains(BorrowedSpell) && ArrayCardToDiscard.Length == BorrowedSpell.DiscardCost;
        }

        public override void PayCosts(SorcererStreetMap Map, int CastingCost, Card[] ArrayCardToDiscard)
        {
            foreach (Card CardToDiscard in ArrayCardToDiscard)
            {
                SpellUser.ListCardInHand.Remove(CardToDiscard);
            }

            CardOwner.ListCardInHand.Remove(BorrowedSpell);
        }

        public override void FinishCast(SorcererStreetMap Map)
        {
        }

        public override void EndTurnAction(SorcererStreetMap Map)
        {
        }

        public override void CancelConfirmation(ActionPanel ConfirmationPanel)
        {
            ConfirmationPanel.CancelPanel();
        }

        public override void ReturnToSpellChoice(SorcererStreetMap Map)
        {
            ReturnToSpellEnd(Map);
        }

        public static void ReturnToSpellEnd(SorcererStreetMap Map)
        {
            List<ActionPanel> ListPanel = Map.ListActionMenuChoice.GetActionPanels();
            for (int P = ListPanel.Count - 1; !(ListPanel[P] is ActionPanelSpellEndPhase); P--)
            {
                Map.ListActionMenuChoice.Remove(ListPanel[P]);
            }
        }
    }
}
