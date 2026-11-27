using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ResetDestroyedCreatureCountEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Reset Destroyed Creature Count";

        public ResetDestroyedCreatureCountEffect()
            : base(Name, false)
        {
        }

        public ResetDestroyedCreatureCountEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.Map.TotalCreaturesDestroyed = 0;
            Params.GlobalContext.TotalCreaturesDestroyed = 0;
            return "Reset destroyed creature count";
        }

        protected override BaseEffect DoCopy()
        {
            return new ResetDestroyedCreatureCountEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
