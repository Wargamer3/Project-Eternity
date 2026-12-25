using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The immunity and the resistance of the target to precision damage count for nothing. Runs at the Before Strike Damage moment.
    public sealed class StrikeIgnoresPrecisionDefensesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Precision Defenses";

        public StrikeIgnoresPrecisionDefensesEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresPrecisionDefensesEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.IgnoresPrecisionDefenses = true;
            return "Ignores precision defenses";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresPrecisionDefensesEffect NewEffect = new StrikeIgnoresPrecisionDefensesEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
