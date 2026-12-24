using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //No territory of the player can be targeted by spells or territory abilities. Ends when the player casts a spell.
    public sealed class EnchantInvisibilityEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Invisibility";

        public EnchantInvisibilityEffect()
            : base(Name, false)
        {
        }

        public EnchantInvisibilityEffect(SorcererStreetBattleParams Params)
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
            long SpellThreat = SpellBoardValue.GetHighestAffordableEnemySpellCardValue(Params.Map, SpellContext.Target) * 2;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, SpellThreat));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TerritoryTargetProtectionEffect Protection = new TerritoryTargetProtectionEffect(Params);
            Protection.Lifetime[0].LifetimeType = HandSpellSource.SpellCastLifetimeType;
            Protection.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Protection, IconHolder.Icons.sprCreatureLandProtection);
            return "Invisibility";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantInvisibilityEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
