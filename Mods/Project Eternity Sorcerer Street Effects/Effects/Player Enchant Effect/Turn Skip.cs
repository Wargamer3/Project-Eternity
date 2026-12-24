using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player's turns are skipped.
    public sealed class TurnSkipEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Turn Skip";

        public TurnSkipEffect()
            : base(Name, false)
        {
        }

        public TurnSkipEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).SkipsTurns = true;
            return "Turn skipped";
        }

        protected override BaseEffect DoCopy()
        {
            return new TurnSkipEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
