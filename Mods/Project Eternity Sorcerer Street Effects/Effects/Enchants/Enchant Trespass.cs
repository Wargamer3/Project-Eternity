using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//For two rounds caster gains the other Players' castle bonus.
    public sealed class EnchantTrespassEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Trespass";

        public EnchantTrespassEffect()
            : base(Name, false)
        {
        }

        public EnchantTrespassEffect(SorcererStreetBattleParams Params)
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
            long LapBonuses = 0;
            foreach (Player ActivePlayer in Params.Map.ListPlayer)
            {
                if (ActivePlayer != SpellContext.Target && ActivePlayer.Inventory != null)
                {
                    int RemainingCheckpoints = Math.Max(0, Params.Map.ListCheckpoint.Count - ActivePlayer.ListPassedCheckpoint.Count);
                    LapBonuses += SpellBoardValue.GetNextLapBonus(Params.Map, ActivePlayer) / (2 * (RemainingCheckpoints + 1));
                }
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, LapBonuses));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldEffect NewGainGoldEffect = new GainGoldEffect(Params);
            NewGainGoldEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewGainGoldEffect.Lifetime[0].LifetimeTypeValue = 2;
            NewGainGoldEffect.Value = "lapbonus";

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetOtherPlayerLapBonusRequirement(Params), NewGainGoldEffect, IconHolder.Icons.sprPlayerDreamTerrain);
            return "Trespass";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantTrespassEffect NewEffect = new EnchantTrespassEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
