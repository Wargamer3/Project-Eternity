using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an ally's reaction spell, without a defense, was cast at the character: only the character is asked, the ally its opponent, as one that returns
    // the favor.
    public sealed class AllyReactionBenefitRequirement : LifeSimRequirement
    {
        public AllyReactionBenefitRequirement()
            : this(null)
        {
        }

        public AllyReactionBenefitRequirement(LifeSimCharacterParams Params)
            : base(AllyReactionBenefitRequirementName, Params)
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
            AllyReactionBenefitRequirement NewRequirement = new AllyReactionBenefitRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
