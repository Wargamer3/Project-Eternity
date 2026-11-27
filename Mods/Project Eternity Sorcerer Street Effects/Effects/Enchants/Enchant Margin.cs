using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player gains 30% of the tolls other players collect.
    public sealed class EnchantMarginEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Margin";

        public EnchantMarginEffect()
            : base(Name, false)
        {
        }

        public EnchantMarginEffect(SorcererStreetBattleParams Params)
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
            TollGainShareEffect NewTollShareEffect = new TollGainShareEffect(Params);
            NewTollShareEffect.SignOperator = Core.Operators.SignOperators.Equal;
            NewTollShareEffect.Value = "30";
            NewTollShareEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewTollShareEffect.Lifetime[0].LifetimeTypeValue = 3;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewTollShareEffect }, IconHolder.Icons.sprPlayerDreamTerrain);
            return "Margin";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMarginEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
