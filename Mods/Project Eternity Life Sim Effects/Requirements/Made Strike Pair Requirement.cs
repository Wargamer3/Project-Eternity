using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character made two Strikes at one target with a pair activity, to which it alone can react.
    public sealed class MadeStrikePairRequirement : LifeSimRequirement
    {
        public MadeStrikePairRequirement()
            : this(null)
        {
        }

        public MadeStrikePairRequirement(LifeSimCharacterParams Params)
            : base(MadeStrikePairRequirementName, Params)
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
            MadeStrikePairRequirement NewRequirement = new MadeStrikePairRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
