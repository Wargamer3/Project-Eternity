using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//User's next lap bonus is increased to 1.5x. Effect ends when user reaches the castle.
    public sealed class EnchantTriumphEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Triumph";

        public EnchantTriumphEffect()
            : base(Name, false)
        {
        }

        public EnchantTriumphEffect(SorcererStreetBattleParams Params)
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
            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, SpellBoardValue.GetNextLapBonus(Params.Map, SpellContext.Target) / 2);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetCastleValueEffect NewSetCastleValueEffect = new SetCastleValueEffect(Params, 1.5f);
            NewSetCastleValueEffect.Lifetime[0].LifetimeType = CastleTerrain.CastleReachedLifetimeType;
            NewSetCastleValueEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, NewSetCastleValueEffect, IconHolder.Icons.sprPlayerTriumph);
            return "Triumph";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantTriumphEffect NewEffect = new EnchantTriumphEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
