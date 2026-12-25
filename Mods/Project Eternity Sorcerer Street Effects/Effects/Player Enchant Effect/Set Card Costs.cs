using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetCardCostsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Card Costs";

        private static readonly string[] ArrayAffectedCardType = new string[] { CreatureCard.CreatureCardType, SpellCard.SpellCardType, ItemCard.ItemCardType };

        private float _Multiplier = 1;

        public SetCardCostsEffect()
            : base(Name, false)
        {
        }

        public SetCardCostsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }


        protected override void Load(BinaryReader BR)
        {
            Multiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(Multiplier);
        }

        public override bool CanActivate()
        {
            return ProjectEternity.Core.Graphics.FloatingPoint.IsFinite(Multiplier) && Multiplier >= 0;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Preview.SpellContext;
            Player CardOwner = SpellContext.Target;
            long CostSavingPerRound = 0;
            foreach (string AffectedCardType in ArrayAffectedCardType)
            {
                Card MostExpensiveCard = GetMostExpensiveCardAI(CardOwner, AffectedCardType, SpellContext);
                if (MostExpensiveCard != null)
                {
                    CostSavingPerRound += CardOwner.GetFinalCardCost(MostExpensiveCard, Params.Map) - Convert.ToInt32(Math.Truncate(MostExpensiveCard.MagicCost * _Multiplier));
                }
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, CostSavingPerRound));
            return true;
        }

        private Card GetMostExpensiveCardAI(Player CardOwner, string CardType, SpellActivationContext SpellContext)
        {
            Card MostExpensiveCard = null;
            int HighestCost = -1;
            foreach (Card HandCard in CardOwner.ListCardInHand)
            {
                if (HandCard == SpellContext.CastingCard || HandCard.CardType != CardType || SpellBoardValue.IsUnknownToAI(HandCard, CardOwner, SpellContext.SpellUser))
                {
                    continue;
                }

                int CardCost = CardOwner.GetFinalCardCost(HandCard, Params.Map);
                if (CardCost > HighestCost)
                {
                    HighestCost = CardCost;
                    MostExpensiveCard = HandCard;
                }
            }

            return MostExpensiveCard;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player.PlayerAbilities Abilities = Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.CreatureCostMultiplier = Multiplier;
            Abilities.SpellCostMultiplier = Multiplier;
            Abilities.ItemCostMultiplier = Multiplier;
            return "Set card costs";
        }

        protected override BaseEffect DoCopy()
        {
            return new SetCardCostsEffect(Params) { Multiplier = Multiplier };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            Multiplier = ((SetCardCostsEffect)Copy).Multiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to card costs.")]
        [DefaultValue(1f)]
        public float Multiplier
        {
            get
            {
                return _Multiplier;
            }
            set
            {
                _Multiplier = value;
            }
        }

        #endregion
    }
}
