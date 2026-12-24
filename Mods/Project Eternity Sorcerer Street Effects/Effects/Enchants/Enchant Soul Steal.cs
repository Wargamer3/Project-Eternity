using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 3 rounds, the player gains 50G each time a creature is destroyed.
    public sealed class EnchantSoulStealEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Soul Steal";

        public EnchantSoulStealEffect()
            : base(Name, false)
        {
        }

        public EnchantSoulStealEffect(SorcererStreetBattleParams Params)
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
            long ExpectedReward = 3L * 50 * Params.Map.TotalCreaturesDestroyed / Math.Max(1, Params.Map.GameTurn);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, ExpectedReward));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldOnCreatureDeathEffect DeathReward = new GainGoldOnCreatureDeathEffect(Params, 50);
            DeathReward.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            DeathReward.Lifetime[0].LifetimeTypeValue = 3;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, DeathReward, IconHolder.Icons.sprCreatureSoulHunt);
            return "Soul Steal";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantSoulStealEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
