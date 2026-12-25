using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Leaps, the jumps and the flights of the character give those who watch it no opening.
    public sealed class PassiveJumpsUnansweredEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Jumps Unanswered";

        public PassiveJumpsUnansweredEffect()
            : base(Name, false)
        {
        }

        public PassiveJumpsUnansweredEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.JumpsWithoutOpening = true;
            return "Jumps unanswered";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveJumpsUnansweredEffect NewEffect = new PassiveJumpsUnansweredEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
