using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class HandSpellSource : SpellSource
    {
        public const string SpellCastLifetimeType = "Sorcerer Street Spell Cast";

        private readonly Player SpellUser;
        private readonly SpellCard HandSpell;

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
                return HandSpell.AnimationSettings;
            }
        }

        public override bool AllowsAnotherCast
        {
            get
            {
                return HandSpell.Doublecast;
            }
        }

        public HandSpellSource(Player SpellUser, SpellCard HandSpell)
        {
            this.SpellUser = SpellUser;
            this.HandSpell = HandSpell;
        }

        public override int GetCastingCost(SorcererStreetMap Map)
        {
            return SpellUser.GetFinalCardCost(HandSpell, Map);
        }

        public override bool CanPayCosts(SorcererStreetMap Map, Card[] ArrayCardToDiscard)
        {
            if (!SpellUser.ListCardInHand.Contains(HandSpell) || ArrayCardToDiscard.Length != HandSpell.DiscardCost
                || SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SpellLimit)
            {
                return false;
            }

            HashSet<Card> SetCardToDiscard = new HashSet<Card>();
            foreach (Card CardToDiscard in ArrayCardToDiscard)
            {
                if (CardToDiscard == HandSpell || !SpellUser.ListCardInHand.Contains(CardToDiscard) || !SetCardToDiscard.Add(CardToDiscard))
                {
                    return false;
                }
            }

            return true;
        }

        public override void PayCosts(SorcererStreetMap Map, int CastingCost, Card[] ArrayCardToDiscard)
        {
            SpellUser.Gold -= CastingCost;
            foreach (Card CardToDiscard in ArrayCardToDiscard)
            {
                SpellUser.ListCardInHand.Remove(CardToDiscard);
            }

            SpellUser.ListCardInHand.Remove(HandSpell);
            if (SpellUser.Enchant != null)
            {
                EnchantHelper.CountDownLifetimes(SpellUser.Enchant, SpellCastLifetimeType);
                EnchantHelper.EndExpiredPlayerEnchant(SpellUser, SpellCastLifetimeType);
            }
        }

        public override void FinishCast(SorcererStreetMap Map)
        {
        }

        public override void EndTurnAction(SorcererStreetMap Map)
        {
        }

        public override void CancelConfirmation(ActionPanel ConfirmationPanel)
        {
            RestoreTargetCamera();
            ConfirmationPanel.RemoveAllSubActionPanels();
        }

        public override void ReturnToSpellChoice(SorcererStreetMap Map)
        {
            List<ActionPanel> ListPanel = Map.ListActionMenuChoice.GetActionPanels();
            for (int P = ListPanel.Count - 1; P >= 0; P--)
            {
                ActionPanel OpenPanel = ListPanel[P];
                if (OpenPanel is ActionPanelSpellCardSelectionPhase)
                {
                    if (SpellUser.IsAIControlled())
                    {
                        ActionPanelCardSelectionPhase.AbandonCard(Map, HandSpell);
                    }
                    OpenPanel.OnSelect();
                    break;
                }

                if (P > 0)
                {
                    Map.ListActionMenuChoice.Remove(OpenPanel);
                }
            }
        }
    }
}
