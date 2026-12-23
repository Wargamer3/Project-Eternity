using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The skill acts at once at its moment: the creature isn't asked, and it spends no reaction, as thorns that hurt what touches them. In any activation of the skill, it counts
    // for all of them.
    public sealed class ActsWithoutReactionRequirement : LifeSimRequirement
    {
        public ActsWithoutReactionRequirement()
            : this(null)
        {
        }

        public ActsWithoutReactionRequirement(LifeSimCharacterParams Params)
            : base(ActsWithoutReactionRequirementName, Params)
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
            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            ActsWithoutReactionRequirement NewRequirement = new ActsWithoutReactionRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
