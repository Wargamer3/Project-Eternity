using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a spell cast on a player's cards and applies its effects on that player.</summary>
    public sealed class CardSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetCardSpellTarget CardSpellTarget;
        private readonly ManualSkill Spell;
        private readonly IReadOnlyList<Card> ListDiscardedCard;

        public CardSpellCast(SorcererStreetMap Map, SorcererStreetCardSpellTarget CardSpellTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.CardSpellTarget = CardSpellTarget;
            this.Spell = Spell;
            this.ListDiscardedCard = ListDiscardedCard;
        }

        protected override bool CanApplySpell()
        {
            if (!CardSpellTarget.CanCastOnChosenCard(Spell, TargetSpellContext))
            {
                return false;
            }

            // A card-type choice becomes a specific card now that the spell is cast.
            if (TargetSpellContext.SelectedCardType != null)
            {
                TargetSpellContext = new SpellActivationContext(TargetSpellContext);
                TargetSpellContext.SelectedCard = CardSpellTarget.GetCardOfSelectedType(TargetSpellContext);
                TargetSpellContext.SelectedCardType = null;
            }

            foreach (Card DiscardedCard in ListDiscardedCard)
            {
                if (DiscardedCard == TargetSpellContext.SelectedCard)
                {
                    return false;
                }
            }

            return true;
        }

        protected override void ExecuteSpell()
        {
            EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, Map.ListPlayer.IndexOf(TargetSpellContext.Target), null, TargetSpellContext);
        }
    }
}
