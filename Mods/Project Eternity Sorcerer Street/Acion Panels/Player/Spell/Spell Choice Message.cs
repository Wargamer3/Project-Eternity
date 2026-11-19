using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellChoiceMessage : ActionPanelSpellChoice
    {
        private readonly Player SpellUser;
        private readonly Card CastingCard;

        public ActionPanelSpellChoiceMessage(SorcererStreetMap Map, Player SpellUser, Card CastingCard, string Message)
            : base(Map, SpellUser, Message, 1)
        {
            this.SpellUser = SpellUser;
            this.CastingCard = CastingCard;
        }

        public static void ShowCastFailure(SorcererStreetMap Map, Player SpellUser, Card CastingCard, TerritoryAbilityCast TerritoryAbility, string Message)
        {
            if (Message == "The selected territory is no longer available.")
            {
                SorcererStreetAudio.PlaySpellMissed(Map);
            }
            Map.Camera3DOverride = null;
            List<ActionPanel> ListPanel = Map.ListActionMenuChoice.GetActionPanels();
            for (int P = ListPanel.Count - 1; P >= 0; P--)
            {
                ActionPanel Panel = ListPanel[P];
                if (TerritoryAbility != null && Panel is ActionPanelUseTerritoryAbility)
                {
                    if (SpellUser.IsPlayerControlled)
                    {
                        Panel.OnSelect();
                    }
                    else
                    {
                        Map.ListActionMenuChoice.Remove(Panel);
                    }
                    break;
                }
                if (TerritoryAbility == null && Panel is ActionPanelSpellCardSelectionPhase)
                {
                    if (!SpellUser.IsPlayerControlled)
                    {
                        ActionPanelCardSelectionPhase.AbandonCard(Map, CastingCard);
                    }
                    Panel.OnSelect();
                    break;
                }
                if (P > 0)
                {
                    Map.ListActionMenuChoice.Remove(Panel);
                }
            }

            if (TerritoryAbility != null && Map.PendingTerritoryAbility == TerritoryAbility)
            {
                Map.CancelTerritoryAbility();
            }
            if (SpellUser.IsPlayerControlled && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellUser, CastingCard, Message));
            }
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return "Back";
        }

        protected override void Choose(int ChoiceIndex)
        {
            if (!SpellUser.IsPlayerControlled)
            {
                ActionPanelCardSelectionPhase.AbandonCard(Map, CastingCard);
            }
        }
    }
}
