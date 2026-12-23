using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The skill of the lasting spell is an answer of the user of the spell instead of the creatures it affects, as a secret it holds over them. In any activation of the skill, it
    // counts for all of them.
    public sealed class SpellUserReactsRequirement : LifeSimRequirement
    {
        public SpellUserReactsRequirement()
            : this(null)
        {
        }

        public SpellUserReactsRequirement(LifeSimCharacterParams Params)
            : base(SpellUserReactsRequirementName, Params)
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
            SpellUserReactsRequirement NewRequirement = new SpellUserReactsRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
