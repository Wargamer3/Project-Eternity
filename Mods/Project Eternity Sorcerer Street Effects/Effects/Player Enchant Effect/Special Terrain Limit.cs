using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Cannot use card shops, temples and fortune tellers.
    public sealed class SpecialTerrainLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Special Terrain Limit";

        public SpecialTerrainLimitEffect()
            : base(Name, false)
        {
        }

        public SpecialTerrainLimitEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).SpecialTerrainLimit = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpecialTerrainLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
