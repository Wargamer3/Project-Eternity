using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a roll made against the character is known: one of its reactions can replace the natural roll.
    public sealed class DefensiveRollRequirement : LifeSimRequirement
    {
        public DefensiveRollRequirement()
            : this(null)
        {
        }

        public DefensiveRollRequirement(LifeSimCharacterParams Params)
            : base(DefensiveRollRequirementName, Params)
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
            DefensiveRollRequirement NewRequirement = new DefensiveRollRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
