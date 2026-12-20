using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent's move is a Stride that is starting, at the Opponent Movement moment.
    public sealed class OpponentStridesRequirement : LifeSimRequirement
    {
        public OpponentStridesRequirement()
            : this(null)
        {
        }

        public OpponentStridesRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Strides", Params)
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
            LifeSimMovementReactionContext ReactionContext = Params.MovementReactionContext;
            return ReactionContext.IsStride && ReactionContext.StartsMoveAction;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentStridesRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
