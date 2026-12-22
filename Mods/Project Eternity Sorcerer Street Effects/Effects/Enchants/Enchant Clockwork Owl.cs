using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantClockworkOwlEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Clockwork Owl";

        public EnchantClockworkOwlEffect()
            : base(Name, false)
        {
        }

        public EnchantClockworkOwlEffect(SorcererStreetBattleParams Params)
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
            ChoseMovementDirectionEffect Direction = new ChoseMovementDirectionEffect(Params);
            Direction.Lifetime[0].LifetimeType = EnchantHelper.NextMoveLifetimeType;
            Direction.Lifetime[0].LifetimeTypeValue = 1;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Direction, IconHolder.Icons.sprPlayerMovement);
            return "Choose Movement Direction";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantClockworkOwlEffect NewEffect = new EnchantClockworkOwlEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
