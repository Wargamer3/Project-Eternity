using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check the character critically failed is only a failure, without another roll. Runs at the Own Roll Fails moment.
    public sealed class OwnRollSoftensCriticalFailureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Own Roll Softens Critical Failure";

        public OwnRollSoftensCriticalFailureEffect()
            : base(Name, false)
        {
        }

        public OwnRollSoftensCriticalFailureEffect(LifeSimCharacterParams Params)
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
            Params.DefensiveRollContext.SoftensCriticalFailure = true;
            return "Only a failure";
        }

        protected override BaseEffect DoCopy()
        {
            return new OwnRollSoftensCriticalFailureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
