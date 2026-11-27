using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Prevents target enemy Player from using creature cards for 2 rounds.
    public sealed class EnchantSilenceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Silence";

        public EnchantSilenceEffect()
            : base(Name, false)
        {
        }

        public EnchantSilenceEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.AISpellPreview.SpellContext;
            long SummonCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, CreatureCard.CreatureCardType);
            int VacantLand = 0;
            foreach (Area ActiveArea in Params.Map.ListArea)
            {
                foreach (TerrainSorcererStreet Territory in ActiveArea.ListTerrainInArea)
                {
                    if (Territory is ElementalTerrain && Territory.PlayerOwner == null)
                    {
                        VacantLand++;
                    }
                }
            }

            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -SummonCost * Math.Min(VacantLand, 2));
            Params.AISpellPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCardUseLimitEffect Restriction = new CreatureCardUseLimitEffect(Params);
            Restriction.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Restriction.Lifetime[0].LifetimeTypeValue = 2;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetOnCreateRequirement(Params), Restriction, IconHolder.Icons.sprPlayerSilence);

            return "Silence";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSilenceEffect NewEffect = new EnchantSilenceEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
