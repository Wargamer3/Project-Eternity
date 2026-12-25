using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user draws cards, more of them with a Synthesis card in hand.
    /// </summary>
    public sealed class DrawCardsWithSynthesisEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Draw Cards With Synthesis";

        private int _NumberOfCards = 2;
        private int _NumberOfCardsWithSynthesis = 3;

        public DrawCardsWithSynthesisEffect()
            : this(null)
        {
        }

        public DrawCardsWithSynthesisEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NumberOfCards = BR.ReadInt32();
            _NumberOfCardsWithSynthesis = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_NumberOfCards);
            BW.Write(_NumberOfCardsWithSynthesis);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            Params.AIEffectPreview.ResourceEstimates.EstimateCardDraw(GetDrawnCards(SpellContext), out bool DrawEstimated);
            return DrawEstimated;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            int DrawnCards = GetDrawnCards(LocalContext.SpellContext);
            LocalContext.SpellContext.SpellUser.DrawCards(Params, DrawnCards);
            return "Drew " + DrawnCards + " Cards";
        }

        private int GetDrawnCards(SpellActivationContext SpellContext)
        {
            foreach (Card HandCard in SpellContext.SpellUser.ListCardInHand)
            {
                if (HandCard != SpellContext.CastingCard && HandCard.HasSynthesis())
                {
                    return _NumberOfCardsWithSynthesis;
                }
            }

            return _NumberOfCards;
        }

        protected override BaseEffect DoCopy()
        {
            DrawCardsWithSynthesisEffect NewEffect = new DrawCardsWithSynthesisEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DrawCardsWithSynthesisEffect Source = (DrawCardsWithSynthesisEffect)Copy;
            _NumberOfCards = Source._NumberOfCards;
            _NumberOfCardsWithSynthesis = Source._NumberOfCardsWithSynthesis;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of cards drawn.")]
        [DefaultValue(2)]
        public int NumberOfCards
        {
            get
            {
                return _NumberOfCards;
            }
            set
            {
                _NumberOfCards = value;
            }
        }

        [Category("Effects")]
        [Description("The number of cards drawn with a Synthesis card in hand.")]
        [DefaultValue(3)]
        public int NumberOfCardsWithSynthesis
        {
            get
            {
                return _NumberOfCardsWithSynthesis;
            }
            set
            {
                _NumberOfCardsWithSynthesis = value;
            }
        }

        #endregion
    }
}
