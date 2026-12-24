using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player cannot be chosen as the target of spells or territory abilities, except those that remove enchantments.
    public sealed class PlayerTargetProtectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Player Target Protection";

        public PlayerTargetProtectionEffect()
            : base(Name, false)
        {
        }

        public PlayerTargetProtectionEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).TargetProtection = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new PlayerTargetProtectionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
