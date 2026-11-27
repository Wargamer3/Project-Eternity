using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player is exempt from tolls during their next move.
    public sealed class EnchantClemencyEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Clemency";

        public EnchantClemencyEffect()
            : base(Name, false)
        {
        }

        public EnchantClemencyEffect(SorcererStreetBattleParams Params)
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
            TollImmunityEffect NewImmunityEffect = new TollImmunityEffect(Params);
            NewImmunityEffect.Lifetime[0].LifetimeType = ShrinePlayerEnchantment.NextMoveLifetime;
            NewImmunityEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewImmunityEffect }, IconHolder.Icons.sprPlayerToll);
            return "Clemency";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantClemencyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
