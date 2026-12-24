using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 5 rounds, spells and territory abilities have no effect on the player, except those that remove enchantments.
    public sealed class EnchantBarrierEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Barrier";

        public EnchantBarrierEffect()
            : base(Name, false)
        {
        }

        public EnchantBarrierEffect(SorcererStreetBattleParams Params)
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
            long SpellThreat = SpellBoardValue.GetPlayerSpellThreat(Params.Map, SpellContext.Target) * 2;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, SpellThreat));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            NeutralizeSpellsEffect Protection = new NeutralizeSpellsEffect(Params);
            Protection.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Protection.Lifetime[0].LifetimeTypeValue = 5;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Protection, IconHolder.Icons.sprPlayerAntiMagic);
            return "Barrier";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantBarrierEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
