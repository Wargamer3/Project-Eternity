using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class FreeCheaperCreatureSummoningEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Free Cheaper Creature Summoning";

        public FreeCheaperCreatureSummoningEffect()
            : base(Name, false)
        {
        }

        public FreeCheaperCreatureSummoningEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).WaiveCreatureCostBelowHighestInPlay = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new FreeCheaperCreatureSummoningEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
