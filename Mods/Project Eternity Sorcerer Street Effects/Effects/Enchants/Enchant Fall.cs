using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player collects 70% of their tolls.
    public sealed class EnchantFallEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Fall";

        public EnchantFallEffect()
            : base(Name, false)
        {
        }

        public EnchantFallEffect(SorcererStreetBattleParams Params)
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
            SetCollectedTollEffect NewCollectedTollEffect = new SetCollectedTollEffect(Params, 0.7f);
            NewCollectedTollEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewCollectedTollEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewCollectedTollEffect }, IconHolder.Icons.sprPlayerToll);
            return "Fall";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantFallEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
