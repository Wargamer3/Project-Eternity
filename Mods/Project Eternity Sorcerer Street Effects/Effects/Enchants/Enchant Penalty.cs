using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player pays 130% of tolls during their next move.
    public sealed class EnchantPenaltyEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Penalty";

        public EnchantPenaltyEffect()
            : base(Name, false)
        {
        }

        public EnchantPenaltyEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetPaidTollEffect NewPaidTollEffect = new SetPaidTollEffect(Params, 1.3f);
            NewPaidTollEffect.Lifetime[0].LifetimeType = ShrinePlayerEnchantment.NextMoveLifetime;
            NewPaidTollEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewPaidTollEffect }, IconHolder.Icons.sprPlayerToll);
            return "Penalty";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantPenaltyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
