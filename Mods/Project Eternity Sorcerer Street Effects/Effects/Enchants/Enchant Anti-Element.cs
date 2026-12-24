using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantAntiElementEffect : SorcererStreetEffect
    {//Target creature cannot receive land effect.
        public static string Name = "Sorcerer Street Enchant Anti-Element";

        public EnchantAntiElementEffect()
            : base(Name, false)
        {
        }

        public EnchantAntiElementEffect(SorcererStreetBattleParams Params)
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
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            string Element = Params.Map.TerrainHolder.ListTerrainType[ExpectedCreatureState.Territory.TerrainTypeIndex];
            CardAbilities CreatureAbilities = ExpectedCreatureState.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            int LandHP = BattleTerrainBonuses.GetLandBonus(CreatureAbilities, Element, ExpectedCreatureState.LandLevel);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -LandHP, 0));

            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext, false, true);
            if (Target.CurrentHP <= 0)
            {
                return "Cannot inflict Anti-Element";
            }

            Target.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new LandBonusLimitEffect(Params), IconHolder.Icons.sprCreatureAntiElement);
            return "Anti-Element";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantAntiElementEffect NewEffect = new EnchantAntiElementEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
