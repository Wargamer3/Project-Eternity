using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can choose to use the critical specialization of its weapon on this Strike.
    public sealed class StrikeCriticalSpecializationAvailableEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Critical Specialization Available";

        public StrikeCriticalSpecializationAvailableEffect()
            : base(Name, false)
        {
        }

        public StrikeCriticalSpecializationAvailableEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.CriticalSpecializationAvailable = true;

            return "Critical specialization available";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCriticalSpecializationAvailableEffect NewEffect = new StrikeCriticalSpecializationAvailableEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
