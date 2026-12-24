using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Every round, the player loses 20G for each spell card in hand. Ends when the player reaches the castle.
    public sealed class EnchantTortureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Torture";

        public EnchantTortureEffect()
            : base(Name, false)
        {
        }

        public EnchantTortureEffect(SorcererStreetBattleParams Params)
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
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            int SpellCardCount = 0;
            foreach (Card HandCard in SpellContext.Target.ListCardInHand)
            {
                if (HandCard.CardType == SpellCard.SpellCardType)
                {
                    SpellCardCount++;
                }
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -20L * SpellCardCount));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldEffect GoldLoss = new GainGoldEffect(Params);
            GoldLoss.Lifetime[0].LifetimeType = CastleTerrain.CastleReachedLifetimeType;
            GoldLoss.Lifetime[0].LifetimeTypeValue = 1;
            GoldLoss.Value = "-20*selfplayer.spells";

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetOnTurnStartRequirement(Params), GoldLoss, IconHolder.Icons.sprPlayerFear);
            return "Torture";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantTortureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
