using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The card drawn at the start of the turn is discarded.
    public sealed class DrawnCardDiscardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Drawn Card Discard";

        public DrawnCardDiscardEffect()
            : base(Name, false)
        {
        }

        public DrawnCardDiscardEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).DrawnCardDiscard = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new DrawnCardDiscardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
