using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The computer plays for the player.
    public sealed class AIControlEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street AI Control";

        public AIControlEffect()
            : base(Name, false)
        {
        }

        public AIControlEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).AIControlled = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new AIControlEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
