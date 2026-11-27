using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player rolls from 1 to 3.
    public sealed class EnchantClingingMudEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Clinging Mud";

        public EnchantClingingMudEffect()
            : base(Name, false)
        {
        }

        public EnchantClingingMudEffect(SorcererStreetBattleParams Params)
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
            SetDiceMinMaxEffect NewDiceRangeEffect = new SetDiceMinMaxEffect(Params, 1, 3);
            NewDiceRangeEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewDiceRangeEffect.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewDiceRangeEffect }, IconHolder.Icons.sprPlayerMovement);
            return "Clinging Mud";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantClingingMudEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
