using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character, dying, is about to attempt a recovery check in a fight.
    public sealed class BeforeRecoveryCheckRequirement : LifeSimRequirement
    {
        public BeforeRecoveryCheckRequirement()
            : this(null)
        {
        }

        public BeforeRecoveryCheckRequirement(LifeSimCharacterParams Params)
            : base(BeforeRecoveryCheckRequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            BeforeRecoveryCheckRequirement NewRequirement = new BeforeRecoveryCheckRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
