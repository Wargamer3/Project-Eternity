using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Refocusing gives the character all its Focus Points back.
    public sealed class PassiveFullRefocusRecoveryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Full Refocus Recovery";

        public PassiveFullRefocusRecoveryEffect()
            : base(Name, false)
        {
        }

        public PassiveFullRefocusRecoveryEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.Focus.FullRefocusRecovery = true;

            return "Full Refocus recovery";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFullRefocusRecoveryEffect NewEffect = new PassiveFullRefocusRecoveryEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
