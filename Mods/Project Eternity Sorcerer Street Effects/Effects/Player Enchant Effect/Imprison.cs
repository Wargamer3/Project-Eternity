using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player skips their turns until an even die roll releases them.
    public sealed class ImprisonEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Imprison";

        public ImprisonEffect()
            : base(Name, false)
        {
        }

        public ImprisonEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).Imprisoned = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new ImprisonEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
