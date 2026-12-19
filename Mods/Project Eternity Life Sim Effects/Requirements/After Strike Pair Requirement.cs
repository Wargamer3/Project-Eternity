using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the two Strikes of a pair activity of the character are made.
    public sealed class AfterStrikePairRequirement : LifeSimRequirement
    {
        public AfterStrikePairRequirement()
            : this(null)
        {
        }

        public AfterStrikePairRequirement(LifeSimCharacterParams Params)
            : base(AfterStrikePairRequirementName, Params)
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
            AfterStrikePairRequirement NewRequirement = new AfterStrikePairRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
