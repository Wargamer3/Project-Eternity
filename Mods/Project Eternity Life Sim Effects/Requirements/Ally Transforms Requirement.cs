using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment right after a polymorph effect started on an ally of the character, which it can answer with a reaction. The opponent is that ally.
    public sealed class AllyTransformsRequirement : LifeSimRequirement
    {
        public AllyTransformsRequirement()
            : this(null)
        {
        }

        public AllyTransformsRequirement(LifeSimCharacterParams Params)
            : base(AllyTransformsRequirementName, Params)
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
            AllyTransformsRequirement NewRequirement = new AllyTransformsRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
