using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an opponent finished a move that provokes reactions, somewhere else than where it started.
    public sealed class OpponentMovedRequirement : LifeSimRequirement
    {
        public OpponentMovedRequirement()
            : this(null)
        {
        }

        public OpponentMovedRequirement(LifeSimCharacterParams Params)
            : base(OpponentMovedRequirementName, Params)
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
            OpponentMovedRequirement NewRequirement = new OpponentMovedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
