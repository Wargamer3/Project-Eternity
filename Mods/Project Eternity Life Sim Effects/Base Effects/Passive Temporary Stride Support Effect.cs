using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strides of the character can cross surfaces that do not hold it, such as water, as with Water Step.
    public sealed class PassiveTemporaryStrideSupportEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Temporary Stride Support";

        public PassiveTemporaryStrideSupportEffect()
            : base(Name, false)
        {
        }

        public PassiveTemporaryStrideSupportEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.TemporaryStrideSupport = true;

            return "Strides cross unsupported surfaces";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTemporaryStrideSupportEffect NewEffect = new PassiveTemporaryStrideSupportEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
