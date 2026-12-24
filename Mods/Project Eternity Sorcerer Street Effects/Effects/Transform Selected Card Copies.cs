using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Every copy of the selected card, in the hands and the books of all players, becomes another card.
    /// </summary>
    public sealed class TransformSelectedCardCopiesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Transform Selected Card Copies";

        private string _CardPath = string.Empty;

        public TransformSelectedCardCopiesEffect()
            : this(null)
        {
        }

        public TransformSelectedCardCopiesEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CardPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CardPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null || SpellContext.SelectedCard == null)
            {
                return false;
            }

            Card Replacement = Card.LoadCard(_CardPath, null, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            int ValueChange = SpellBoardValue.GetCardValueForAI(Replacement) - SpellBoardValue.GetCardValueForAI(SpellContext.SelectedCard);
            long EstimatedValue = 0;
            foreach (Player CardOwner in Params.Map.ListPlayer)
            {
                if (CardOwner.Inventory != null)
                {
                    int CopyCount = CountCopies(CardOwner.ListCardInHand, SpellContext.SelectedCard, SpellContext.CastingCard);
                    CopyCount += CountCopies(CardOwner.ListRemainingCardInDeck, SpellContext.SelectedCard, SpellContext.CastingCard);
                    SpellActivationContext CardOwnerContext = new SpellActivationContext(SpellContext);
                    CardOwnerContext.Target = CardOwner;
                    EstimatedValue += SpellBoardValue.GetTargetGoldEstimateForSpellUser(CardOwnerContext, ValueChange * CopyCount);
                }
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            Card SelectedCard = SpellContext.SelectedCard;
            Card Replacement = Card.LoadCard(_CardPath, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            foreach (Player CardOwner in Params.Map.ListPlayer)
            {
                if (CardOwner.Inventory != null)
                {
                    ReplaceCopies(CardOwner.ListCardInHand, SelectedCard, SpellContext.CastingCard, Replacement);
                    ReplaceCopies(CardOwner.ListRemainingCardInDeck, SelectedCard, SpellContext.CastingCard, Replacement);
                }
            }

            return SelectedCard.Name + " becomes " + Replacement.Name;
        }

        private static bool IsCopy(Card ComparedCard, Card SelectedCard, Card CastingCard)
        {
            return ComparedCard != CastingCard && ComparedCard.CardType == SelectedCard.CardType && ComparedCard.Path == SelectedCard.Path;
        }

        private static int CountCopies(List<Card> ListCard, Card SelectedCard, Card CastingCard)
        {
            int CopyCount = 0;
            foreach (Card ComparedCard in ListCard)
            {
                if (IsCopy(ComparedCard, SelectedCard, CastingCard))
                {
                    CopyCount++;
                }
            }

            return CopyCount;
        }

        private void ReplaceCopies(List<Card> ListCard, Card SelectedCard, Card CastingCard, Card Replacement)
        {
            for (int C = 0; C < ListCard.Count; C++)
            {
                if (IsCopy(ListCard[C], SelectedCard, CastingCard))
                {
                    ListCard[C] = Replacement.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                }
            }
        }

        protected override BaseEffect DoCopy()
        {
            TransformSelectedCardCopiesEffect NewEffect = new TransformSelectedCardCopiesEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TransformSelectedCardCopiesEffect Source = (TransformSelectedCardCopiesEffect)Copy;
            _CardPath = Source._CardPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the card that replaces the copies, with its type folder.")]
        [DefaultValue("")]
        public string CardPath
        {
            get
            {
                return _CardPath;
            }
            set
            {
                _CardPath = value;
            }
        }

        #endregion
    }
}
