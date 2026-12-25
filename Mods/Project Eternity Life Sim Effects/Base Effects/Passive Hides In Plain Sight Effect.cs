using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Hide and Sneak without cover nor concealment, and stays hidden without them, as one whose double draws the eyes. Runs at the Refresh Passive Bonuses
    // moment.
    public sealed class PassiveHidesInPlainSightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Hides In Plain Sight";

        public PassiveHidesInPlainSightEffect()
            : base(Name, false)
        {
        }

        public PassiveHidesInPlainSightEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.HidesInPlainSight = true;
            return "Hides in plain sight";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveHidesInPlainSightEffect NewEffect = new PassiveHidesInPlainSightEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
