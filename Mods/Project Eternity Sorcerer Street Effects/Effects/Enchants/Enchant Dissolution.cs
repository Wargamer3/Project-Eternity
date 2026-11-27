using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player cannot collect tolls.
    public sealed class EnchantDissolutionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Dissolution";

        public EnchantDissolutionEffect()
            : base(Name, false)
        {
        }

        public EnchantDissolutionEffect(SorcererStreetBattleParams Params)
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
            TollCollectionLimitEffect NewTollLimitEffect = new TollCollectionLimitEffect(Params);
            NewTollLimitEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewTollLimitEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewTollLimitEffect }, IconHolder.Icons.sprPlayerToll);
            return "Dissolution";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantDissolutionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
