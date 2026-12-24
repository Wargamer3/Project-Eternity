using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the creature finished a move of its own, a Step included. Only what needs no reaction answers, as a spell on the creature that hurts it when it goes too far.
    public sealed class FinishedMoveRequirement : LifeSimRequirement
    {
        public FinishedMoveRequirement()
            : this(null)
        {
        }

        public FinishedMoveRequirement(LifeSimCharacterParams Params)
            : base(FinishedMoveRequirementName, Params)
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
            return new FinishedMoveRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
