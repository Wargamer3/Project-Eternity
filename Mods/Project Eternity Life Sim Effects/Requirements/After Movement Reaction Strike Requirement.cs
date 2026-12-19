using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the Strike the character made against a moving opponent is over. For the skills that follow the effect that started the Strike.
    public sealed class AfterMovementReactionStrikeRequirement : LifeSimRequirement
    {
        public AfterMovementReactionStrikeRequirement()
            : this(null)
        {
        }

        public AfterMovementReactionStrikeRequirement(LifeSimCharacterParams Params)
            : base(AfterMovementReactionStrikeRequirementName, Params)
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
            AfterMovementReactionStrikeRequirement NewRequirement = new AfterMovementReactionStrikeRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
