using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player gains 150% from castles until they reach the castle.
    public sealed class EnchantVictoryFeastEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Victory Feast";

        public EnchantVictoryFeastEffect()
            : base(Name, false)
        {
        }

        public EnchantVictoryFeastEffect(SorcererStreetBattleParams Params)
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
            SetCastleValueEffect NewCastleValueEffect = new SetCastleValueEffect(Params, 1.5f);
            NewCastleValueEffect.Lifetime[0].LifetimeType = CastleTerrain.CastleReachedLifetimeType;
            NewCastleValueEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewCastleValueEffect }, IconHolder.Icons.sprPlayerTriumph);
            return "Victory Feast";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantVictoryFeastEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
