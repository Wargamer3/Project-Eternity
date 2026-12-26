using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character guards itself from the ground: it isn't off-guard for being prone.
    public sealed class PassiveProneGuardEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Prone Guard";

        public PassiveProneGuardEffect()
            : base(Name, false)
        {
        }

        public PassiveProneGuardEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.GuardsWhileProne = true;
            return "Guards while prone";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveProneGuardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
