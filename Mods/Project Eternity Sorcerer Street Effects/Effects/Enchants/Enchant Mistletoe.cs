using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 2 rounds, the player gains 50G each time any player rolls a 5 to 7.
    public sealed class EnchantMistletoeEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Mistletoe";

        public EnchantMistletoeEffect()
            : base(Name, false)
        {
        }

        public EnchantMistletoeEffect(SorcererStreetBattleParams Params)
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
            long ExpectedReward = 0;
            foreach (Player RollingPlayer in Params.Map.ListPlayer)
            {
                if (RollingPlayer.TeamIndex < 0)
                {
                    continue;
                }

                Player.PlayerAbilities Abilities = RollingPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                ActionPanelRollDicePhase.GetDiceRange(Params.Map, Abilities, out int LowestRoll, out int HighestRoll);
                int RewardedRollCount = Math.Max(0, Math.Min(HighestRoll, 7) - Math.Max(LowestRoll, 5) + 1);
                ExpectedReward += 2 * 50 * RewardedRollCount / (HighestRoll - LowestRoll + 1);
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, ExpectedReward));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldOnRollEffect RollReward = new GainGoldOnRollEffect(Params, 5, 7, 50);
            RollReward.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            RollReward.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, RollReward, IconHolder.Icons.sprPlayerFairyLight);
            return "Mistletoe";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMistletoeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
