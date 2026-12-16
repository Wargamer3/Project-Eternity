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

        public static void ShowCastFailure(SorcererStreetMap Map, Player SpellUser, Card CastingCard, SpellSource Source, string Message)
        {
            if (Source.CreatureTargetSelection != null)
            {
                Source.RestoreTargetCamera();
            }
            else
            {
                Map.Camera3DOverride = null;
            }
            Source.ReturnToSpellChoice(Map);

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
