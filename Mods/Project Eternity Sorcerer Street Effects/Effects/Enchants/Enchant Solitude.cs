using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Battles on target territory have no support from adjacent creatures.
    public sealed class EnchantSolitudeEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Solitude";

        public EnchantSolitudeEffect()
            : base(Name, false)
        {
        }

        public EnchantSolitudeEffect(SorcererStreetBattleParams Params)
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

            int LostST = BattleTerrainBonuses.GetSupportBonus(Params.Map.ListSummonedCreature, ExpectedCreatureState.Territory, ExpectedCreatureState.Owner.TeamIndex);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, 0, -LostST));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext, false, true);
            if (Target.CurrentHP <= 0)
            {
                return "Cannot inflict Solitude";
            }

            Target.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new AdjacentSupportLimitEffect(Params), IconHolder.Icons.sprCreatureSenility);
            return "Solitude";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantSolitudeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
