using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target is off-guard against this Strike alone. Runs at the Before Strike Roll moment.
    public sealed class StrikeMakesTargetOffGuardEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Makes Target Off-Guard";

        public StrikeMakesTargetOffGuardEffect()
            : base(Name, false)
        {
        }

        public StrikeMakesTargetOffGuardEffect(LifeSimCharacterParams Params)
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

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.MakesTargetOffGuard = true;
            return "Off-guard";
        }

        protected override BaseEffect DoCopy()
        {
            return new StrikeMakesTargetOffGuardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
