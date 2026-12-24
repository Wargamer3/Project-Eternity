using System;
using System.IO;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // For 4 rounds, the target player gains 200G each time they destroy a creature in battle.
    public sealed class EnchantHuntersSongEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Hunter's Song";

        public EnchantHuntersSongEffect()
            : base(Name, false)
        {
        }

        public EnchantHuntersSongEffect(SorcererStreetBattleParams Params)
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
            long Bounty = 0;

            foreach (TerrainSorcererStreet ActiveTerritory in SpellContext.Target.ListSummonedCreature)
            {
                AIExpectedCreatureState Defender = new AIExpectedCreatureState(ActiveTerritory);
                Bounty += Math.Min(Defender.EstimateBattleStatChangeInGold(Params.Map, 20, 0), ActiveTerritory.DefendingCreature.MaxHP * 5L);
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, Bounty));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldEffect Reward = new GainGoldEffect(Params)
            {
                Value = "200"
            };

            Reward.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Reward.Lifetime[0].LifetimeTypeValue = 4;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetUponVictoryRequirement(Params), Reward, IconHolder.Icons.sprPlayerFairyLight);

            return "Hunter's Song";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantHuntersSongEffect NewEffect = new EnchantHuntersSongEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
