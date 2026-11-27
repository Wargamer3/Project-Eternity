using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player rolls from 6 to 8.
    public sealed class EnchantWingsOfTheDragonEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Wings of the Dragon";

        public EnchantWingsOfTheDragonEffect()
            : base(Name, false)
        {
        }

        public EnchantWingsOfTheDragonEffect(SorcererStreetBattleParams Params)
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
            SetDiceMinMaxEffect NewDiceRangeEffect = new SetDiceMinMaxEffect(Params, 6, 8);
            NewDiceRangeEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewDiceRangeEffect.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewDiceRangeEffect }, IconHolder.Icons.sprPlayerMovement);
            return "Wings of the Dragon";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWingsOfTheDragonEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
