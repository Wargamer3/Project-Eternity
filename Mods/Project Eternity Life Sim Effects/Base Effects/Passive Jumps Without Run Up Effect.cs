using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The High Jumps and the Long Jumps of the character need no run-up. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveJumpsWithoutRunUpEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Jumps Without Run Up";

        public PassiveJumpsWithoutRunUpEffect()
            : base(Name, false)
        {
        }

        public PassiveJumpsWithoutRunUpEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.JumpsWithoutRunUp = true;
            return "Jumps without a run-up";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveJumpsWithoutRunUpEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
