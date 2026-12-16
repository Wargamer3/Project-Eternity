using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Discard choice opened by a spell confirmation panel. Once the last discard is chosen, that confirmation casts its spell.</summary>
    public sealed class ActionPanelSpellConfirmationDiscards : ActionPanelSpellDiscards
    {
        private readonly ActionPanelSpellConfirmation Confirmation;
        private readonly Player SpellUser;
        private readonly Card CastingCard;
        private readonly SpellSource Source;

        public ActionPanelSpellConfirmationDiscards(SorcererStreetMap Map, ActionPanelSpellConfirmation Confirmation, Player SpellUser, Card CastingCard, SpellSource Source, int DiscardCost,
            Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard)
            : base(Map, SpellUser, CastingCard, Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, null)
        {
            this.Confirmation = Confirmation;
            this.SpellUser = SpellUser;
            this.CastingCard = CastingCard;
            this.Source = Source;
        }

        protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            return new ActionPanelSpellConfirmationDiscards(Map, Confirmation, SpellUser, CastingCard, Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard);
        }

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            Confirmation.CastSpell(ListDiscardedCard);
        }
    }
}
