using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target creature receives land effect from lands of any element.
    public sealed class EnchantMimicryEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Enchant Mimicry";

        public EnchantMimicryEffect()
            : base(Name, false)
        {
        }

        public EnchantMimicryEffect(SorcererStreetBattleParams Params)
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

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            string Element = Params.Map.TerrainHolder.ListTerrainType[ExpectedCreatureState.Territory.TerrainTypeIndex];
            int ExistingLandHP = BattleTerrainBonuses.GetLandBonus(ExpectedCreatureState.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), Element, ExpectedCreatureState.LandLevel);

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, ExpectedCreatureState.LandLevel * 10 - ExistingLandHP, 0));

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new DisableLandBonusRestrictionsEffect(Params), IconHolder.Icons.sprCreatureMimicry);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            EnchantMimicryEffect NewEffect = new EnchantMimicryEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
