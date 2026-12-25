using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A spell offered by a spell circle. It is cast without paying its cost and is not in the hand of the player.
    /// </summary>
    public sealed class SpellCircleSource : SpellSource
    {
        private readonly Player SpellUser;
        private readonly SpellCard OfferedSpell;
        private readonly ActionPanelSpellCircle SpellCircle;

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
                return OfferedSpell.AnimationSettings;
            }
        }

        public override bool AllowsAnotherCast
        {
            get
            {
                return false;
            }
        }

        public SpellCircleSource(Player SpellUser, SpellCard OfferedSpell, ActionPanelSpellCircle SpellCircle)
        {
            this.SpellUser = SpellUser;
            this.OfferedSpell = OfferedSpell;
            this.SpellCircle = SpellCircle;
        }

        public override int GetCastingCost(SorcererStreetMap Map)
        {
            return 0;
        }

        public override bool CanPayCosts(SorcererStreetMap Map, Card[] ArrayCardToDiscard)
        {
            return !SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SpellLimit;
        }

        public override void PayCosts(SorcererStreetMap Map, int CastingCost, Card[] ArrayCardToDiscard)
        {
            foreach (Card CardToDiscard in ArrayCardToDiscard)
            {
                SpellUser.ListCardInHand.Remove(CardToDiscard);
            }
        }

        public override void FinishCast(SorcererStreetMap Map)
        {
            SpellCircle.EndSpellChoice();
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
            for (int P = ListPanel.Count - 1; ListPanel[P] != SpellCircle; P--)
            {
                Map.ListActionMenuChoice.Remove(ListPanel[P]);
            }

            if (SpellUser.IsAIControlled())
            {
                SpellCircle.EndSpellChoice();
            }
        }
    }
}
