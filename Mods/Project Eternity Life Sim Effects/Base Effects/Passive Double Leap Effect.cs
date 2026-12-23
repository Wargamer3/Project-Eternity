using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each Leap of the character goes twice as far, as on legs with powerful springs. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveDoubleLeapEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Double Leap";

        public PassiveDoubleLeapEffect()
            : base(Name, false)
        {
        }

        public PassiveDoubleLeapEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.LeapsTwiceAsFar = true;
            return "Leaps twice as far";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveDoubleLeapEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
