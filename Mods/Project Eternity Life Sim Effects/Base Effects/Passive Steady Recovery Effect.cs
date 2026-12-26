using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The recovery checks of the character don't get harder as it is closer to death.
    public sealed class PassiveSteadyRecoveryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Steady Recovery";

        public PassiveSteadyRecoveryEffect()
            : base(Name, false)
        {
        }

        public PassiveSteadyRecoveryEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.RecoversSteadily = true;
            return "Steady recovery";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveSteadyRecoveryEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
