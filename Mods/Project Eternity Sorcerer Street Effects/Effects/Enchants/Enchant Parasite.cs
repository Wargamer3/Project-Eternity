using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The creature's owner loses 100G at the end of each of its battles.
    public sealed class EnchantParasiteEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Parasite";

        public EnchantParasiteEffect()
            : base(Name, false)
        {
        }

        public EnchantParasiteEffect(SorcererStreetBattleParams Params)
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

            long BattleValue = ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, 20, 0);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, -Math.Min(100, BattleValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldEffect GoldLoss = new GainGoldEffect(Params);
            GoldLoss.Target = GainGoldEffect.Targets.Self;
            GoldLoss.Value = "-100";

            SorcererStreetBattleEndRequirement BattleEnd = new SorcererStreetBattleEndRequirement(Params);
            BattleEnd.RunsWhenDefeatedOrSuppressed = true;
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreateEnchant(Name, BattleEnd, GoldLoss, IconHolder.Icons.sprCreaturePoison);
            return "Parasite";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantParasiteEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
