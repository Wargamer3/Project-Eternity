using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user draws a creature that they raised, or other cards when their book has none left.
    /// </summary>
    public sealed class DrawRaisedCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Draw Raised Creature";

        private int _NumberOfOtherCards = 2;

        public DrawRaisedCreatureEffect()
            : this(null)
        {
        }

        public DrawRaisedCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NumberOfOtherCards = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_NumberOfOtherCards);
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

            Card RaisedCard = GetRaisedCard(SpellContext.SpellUser);
            if (RaisedCard == null)
            {
                Params.AIEffectPreview.ResourceEstimates.EstimateCardDraw(_NumberOfOtherCards, out bool DrawEstimated);
                return DrawEstimated;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetExpectedDrawValue(new List<Card>() { RaisedCard }));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            Card RaisedCard = GetRaisedCard(SpellUser);
            if (RaisedCard == null)
            {
                SpellUser.DrawCards(Params, _NumberOfOtherCards);
                return "Drew " + _NumberOfOtherCards + " Cards";
            }

            SpellUser.ListRemainingCardInDeck.Remove(RaisedCard);
            SpellUser.ListCardInHand.Add(RaisedCard);
            return "Drew " + RaisedCard.Name;
        }

        private static Card GetRaisedCard(Player SpellUser)
        {
            foreach (Card BookCard in SpellUser.ListRemainingCardInDeck)
            {
                if (BookCard.RaisedCreature != null)
                {
                    return BookCard;
                }
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            DrawRaisedCreatureEffect NewEffect = new DrawRaisedCreatureEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DrawRaisedCreatureEffect Source = (DrawRaisedCreatureEffect)Copy;
            _NumberOfOtherCards = Source._NumberOfOtherCards;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of cards drawn when the book has no creature raised by the spell user.")]
        [DefaultValue(2)]
        public int NumberOfOtherCards
        {
            get
            {
                return _NumberOfOtherCards;
            }
            set
            {
                _NumberOfOtherCards = value;
            }
        }

        #endregion
    }
}
