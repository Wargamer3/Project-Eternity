using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character doesn't help to flank, as a familiar that can't Strike. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveCannotFlankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Cannot Flank";

        public PassiveCannotFlankEffect()
            : base(Name, false)
        {
        }

        public PassiveCannotFlankEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.CannotFlank = true;
            return "Can't flank";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveCannotFlankEffect NewEffect = new PassiveCannotFlankEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
