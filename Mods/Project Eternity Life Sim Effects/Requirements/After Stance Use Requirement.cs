using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character has used a stance capability, whether it entered the stance or was disrupted.
    public sealed class AfterStanceUseRequirement : LifeSimRequirement
    {
        public AfterStanceUseRequirement()
            : this(null)
        {
        }

        public AfterStanceUseRequirement(LifeSimCharacterParams Params)
            : base(AfterStanceUseRequirementName, Params)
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
            AfterStanceUseRequirement NewRequirement = new AfterStanceUseRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
