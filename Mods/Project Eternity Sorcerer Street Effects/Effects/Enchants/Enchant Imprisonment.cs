using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player skips their turns until an even die roll releases them.
    public sealed class EnchantImprisonmentEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Imprisonment";

        public EnchantImprisonmentEffect()
            : base(Name, false)
        {
        }

        public EnchantImprisonmentEffect(SorcererStreetBattleParams Params)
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
            ImprisonEffect NewImprisonEffect = new ImprisonEffect(Params);

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewImprisonEffect }, IconHolder.Icons.sprPlayerImprisonment);
            return "Imprisonment";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantImprisonmentEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
