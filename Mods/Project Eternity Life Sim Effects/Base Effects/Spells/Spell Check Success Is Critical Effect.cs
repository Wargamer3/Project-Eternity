using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A success of the check of the action is a critical success.
    public sealed class SpellCheckSuccessIsCriticalEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Success Is Critical";

        public SpellCheckSuccessIsCriticalEffect()
            : base(Name, false)
        {
        }

        public SpellCheckSuccessIsCriticalEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.UserCheck.SuccessIsCritical = true;
            return "Successes are critical";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCheckSuccessIsCriticalEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
