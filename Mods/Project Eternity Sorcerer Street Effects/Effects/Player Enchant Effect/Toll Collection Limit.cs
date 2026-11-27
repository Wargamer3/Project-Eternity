using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TollCollectionLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Toll Collection Limit";

        public TollCollectionLimitEffect()
            : base(Name, false)
        {
        }

        public TollCollectionLimitEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).TollLimit = true;

            return "Toll Collection Limit";
        }

        protected override BaseEffect DoCopy()
        {
            return new TollCollectionLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
