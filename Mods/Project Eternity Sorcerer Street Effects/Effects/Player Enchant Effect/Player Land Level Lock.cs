using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayerLandLevelLockEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Player Land Level Lock";

        public PlayerLandLevelLockEffect()
            : base(Name, false)
        {
        }

        public PlayerLandLevelLockEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Owner.GetCurrentAbilities(LocalContext.EffectActivationPhase).LandLevelLock = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            PlayerLandLevelLockEffect NewEffect = new PlayerLandLevelLockEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
