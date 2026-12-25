using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Shows the hidden cards in the hand of the target player to the spell user.
    /// </summary>
    public sealed class LookAtHiddenCardsEffect : SorcererStreetEffect
    {
        private sealed class HiddenCardView : ActionPanelSpellCardChoice
        {
            private readonly List<Card> ListHiddenCard;

            public HiddenCardView(SorcererStreetMap Map, Player SpellUser, Player HandOwner, List<Card> ListHiddenCard)
                : base(Map, SpellUser, null, "Hidden cards of " + HandOwner.Name, ListHiddenCard.Count)
            {
                this.ListHiddenCard = ListHiddenCard;
            }

            protected override Card GetChoiceCard(int ChoiceIndex)
            {
                return ListHiddenCard[ChoiceIndex];
            }

            protected override void Choose(int ChoiceIndex)
            {
            }
        }

        public static string Name = "Sorcerer Street Look At Hidden Cards";

        public LookAtHiddenCardsEffect()
            : this(null)
        {
        }

        public LookAtHiddenCardsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            return Params.AIEffectPreview.SpellContext != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            List<Card> ListHiddenCard = new List<Card>();
            foreach (Card HandCard in SpellContext.Target.ListCardInHand)
            {
                if (HandCard.IsHidden)
                {
                    ListHiddenCard.Add(HandCard);
                }
            }

            if (ListHiddenCard.Count > 0 && !SpellContext.SpellUser.IsAIControlled())
            {
                SpellContext.FollowUp.AddEffectChoice(new HiddenCardView(Params.Map, SpellContext.SpellUser, SpellContext.Target, ListHiddenCard));
            }

            return "Look at " + ListHiddenCard.Count + " hidden cards";
        }

        protected override BaseEffect DoCopy()
        {
            return new LookAtHiddenCardsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
