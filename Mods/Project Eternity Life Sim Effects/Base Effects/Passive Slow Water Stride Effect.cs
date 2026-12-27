using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strides of the character in a straight line cross level water, whatever ground it ran on before, at half its Speed. It falls in when one ends there. Runs at the
    // Refresh Passive Bonuses moment.
    public sealed class PassiveSlowWaterStrideEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Slow Water Stride";

        public PassiveSlowWaterStrideEffect()
            : base(Name, false)
        {
        }

        public PassiveSlowWaterStrideEffect(LifeSimCharacterParams Params)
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
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.LowerWaterStrideGround(0);
            Combat.CrossesWaterSlowly = true;
            return "Strides over water";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveSlowWaterStrideEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
