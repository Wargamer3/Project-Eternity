using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TransformBookCardsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Transform Book Cards";

        private int _NumberOfCards = 2;
        private string _CardName = "";

        public TransformBookCardsEffect()
            : base(Name, false)
        {
        }

        public TransformBookCardsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            NumberOfCards = BR.ReadInt32();
            CardName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(NumberOfCards);
            BW.Write(CardName);
        }


        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            Card Replacement = Card.LoadCard(CardName, null, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);

            int Count = Math.Min(NumberOfCards, SpellContext.Target.ListRemainingCardInDeck.Count);
            long OriginalValue = SpellBoardValue.GetExpectedDrawValue(SpellContext.Target.ListRemainingCardInDeck);
            long TargetValue = (SpellBoardValue.GetCardValueForAI(Replacement) - OriginalValue) * Count / 2;

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, TargetValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player Target = LocalContext.SelfCreature.Owner;
            int[] ArrayCardIndex = new int[Target.ListRemainingCardInDeck.Count];
            for (int C = 0; C < ArrayCardIndex.Length; C++)
            {
                ArrayCardIndex[C] = C;
            }
            int CardCount = Math.Min(NumberOfCards, ArrayCardIndex.Length);
            Card[] ArrayReplacementCard = new Card[CardCount];
            for (int C = 0; C < CardCount; C++)
            {
                ArrayReplacementCard[C] = Card.LoadCard(CardName, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            }
            for (int C = 0; C < CardCount; C++)
            {
                int ChosenCardIndex = C + RandomHelper.Next(ArrayCardIndex.Length - C);
                int CardIndex = ArrayCardIndex[ChosenCardIndex];
                ArrayCardIndex[ChosenCardIndex] = ArrayCardIndex[C];
                Target.ListRemainingCardInDeck[CardIndex] = ArrayReplacementCard[C];
            }
            return "Transform " + CardCount + " Book Cards";
        }

        protected override BaseEffect DoCopy()
        {
            return new TransformBookCardsEffect(Params) { NumberOfCards = NumberOfCards, CardName = CardName };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TransformBookCardsEffect Source = (TransformBookCardsEffect)Copy;
            NumberOfCards = Source.NumberOfCards;
            CardName = Source.CardName;
        }

        #region Properties

        [Category("Effect")]
        [Description("The number of cards to replace in the book.")]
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

        [Category("Effect")]
        [Description("Replacement card path, including card folder.")]
        [DefaultValue("")]
        public string CardName
        {
            get
            {
                return _CardName;
            }
            set
            {
                _CardName = value;
            }
        }

        #endregion
    }
}
