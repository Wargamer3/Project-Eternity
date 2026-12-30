using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a Strike of the character has missed.
    public sealed class AfterStrikeMissedRequirement : LifeSimRequirement
    {
        public AfterStrikeMissedRequirement()
            : this(null)
        {
        }

        public AfterStrikeMissedRequirement(LifeSimCharacterParams Params)
            : base(AfterStrikeMissedRequirementName, Params)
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
            AfterStrikeMissedRequirement NewRequirement = new AfterStrikeMissedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
