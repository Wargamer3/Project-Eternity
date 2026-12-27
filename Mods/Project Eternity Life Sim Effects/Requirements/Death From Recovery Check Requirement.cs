using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature would die of a recovery check it just failed. At the Would Die moment.
    public sealed class DeathFromRecoveryCheckRequirement : LifeSimRequirement
    {
        public DeathFromRecoveryCheckRequirement()
            : this(null)
        {
        }

        public DeathFromRecoveryCheckRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Death From Recovery Check", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.Trigger.Death.DyingValueBeforeCheck > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            return new DeathFromRecoveryCheckRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
