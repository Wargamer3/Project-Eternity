using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a hostile opponent moves in a way that provokes reactions.
    public sealed class OpponentMovementRequirement : LifeSimRequirement
    {
        public OpponentMovementRequirement()
            : this(null)
        {
        }

        public OpponentMovementRequirement(LifeSimCharacterParams Params)
            : base(OpponentMovementRequirementName, Params)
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
            OpponentMovementRequirement NewRequirement = new OpponentMovementRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
