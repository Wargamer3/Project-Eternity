using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 2 rounds, the computer plays for the player.
    public sealed class EnchantHauntEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Haunt";

        public EnchantHauntEffect()
            : base(Name, false)
        {
        }

        public EnchantHauntEffect(SorcererStreetBattleParams Params)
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
            long LostControlValue = 0;
            if (!SpellContext.Target.IsAIControlled())
            {
                LostControlValue = -50 * 2;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, LostControlValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            AIControlEffect Control = new AIControlEffect(Params);
            Control.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Control.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Control, IconHolder.Icons.sprCreatureConfusion);
            return "Haunt";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHauntEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
