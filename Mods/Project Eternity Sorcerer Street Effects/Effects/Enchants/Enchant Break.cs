using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player cannot use item cards.
    public sealed class EnchantBreakEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Break";

        public EnchantBreakEffect()
            : base(Name, false)
        {
        }

        public EnchantBreakEffect(SorcererStreetBattleParams Params)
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
            ItemCardUseLimitEffect NewItemLimitEffect = new ItemCardUseLimitEffect(Params);
            NewItemLimitEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewItemLimitEffect.Lifetime[0].LifetimeTypeValue = 3;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewItemLimitEffect }, IconHolder.Icons.sprPlayerSinkingSong);
            return "Break";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantBreakEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
