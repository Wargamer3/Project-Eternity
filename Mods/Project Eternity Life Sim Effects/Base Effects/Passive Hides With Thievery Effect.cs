using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character keeps what it hides on the move, with Thievery instead of Stealth.
    public sealed class PassiveHidesWithThieveryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Hides With Thievery";

        public PassiveHidesWithThieveryEffect()
            : base(Name, false)
        {
        }

        public PassiveHidesWithThieveryEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.TheftTraining.HidesWithThievery = true;
            return "Hides with Thievery";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveHidesWithThieveryEffect NewEffect = new PassiveHidesWithThieveryEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
