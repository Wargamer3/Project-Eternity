using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The critical specialization effect of the weapon has its greater form on this Strike, as with a grievous weapon. Runs at the Before Strike Roll moment.
    public sealed class StrikeCriticalSpecializationIncreasedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Critical Specialization Increased";

        public StrikeCriticalSpecializationIncreasedEffect()
            : base(Name, false)
        {
        }

        public StrikeCriticalSpecializationIncreasedEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.CriticalSpecializationIncreased = true;

            return "Critical specialization increased";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCriticalSpecializationIncreasedEffect NewEffect = new StrikeCriticalSpecializationIncreasedEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
