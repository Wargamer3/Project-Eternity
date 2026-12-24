using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Every round, the player loses 5G. Ends when the player reaches the castle.
    public sealed class EnchantMindBlastEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Mind Blast";

        private const int GoldLostPerRound = 5;
        private const int RoundsPerLapForAI = 6;

        public EnchantMindBlastEffect()
            : base(Name, false)
        {
        }

        public EnchantMindBlastEffect(SorcererStreetBattleParams Params)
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
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -GoldLostPerRound * RoundsPerLapForAI));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldEffect GoldLoss = new GainGoldEffect(Params);
            GoldLoss.Lifetime[0].LifetimeType = CastleTerrain.CastleReachedLifetimeType;
            GoldLoss.Lifetime[0].LifetimeTypeValue = 1;
            GoldLoss.Value = "-" + GoldLostPerRound;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetOnTurnStartRequirement(Params), GoldLoss, IconHolder.Icons.sprPlayerFear);
            return "Mind Blast";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMindBlastEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
