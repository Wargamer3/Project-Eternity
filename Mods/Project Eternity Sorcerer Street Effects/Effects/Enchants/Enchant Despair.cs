using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 2 rounds, the card the player draws each turn is discarded.
    public sealed class EnchantDespairEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Despair";

        public EnchantDespairEffect()
            : base(Name, false)
        {
        }

        public EnchantDespairEffect(SorcererStreetBattleParams Params)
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
            long LostCardValue = SpellBoardValue.GetExpectedDrawValue(SpellContext.Target.ListRemainingCardInDeck) * 2;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -LostCardValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            DrawnCardDiscardEffect DrawLimit = new DrawnCardDiscardEffect(Params);
            DrawLimit.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            DrawLimit.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, DrawLimit, IconHolder.Icons.sprPlayerWaste);
            return "Despair";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantDespairEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
