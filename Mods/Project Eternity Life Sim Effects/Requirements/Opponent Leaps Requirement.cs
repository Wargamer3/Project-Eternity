using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent's move is a Leap that is starting, at the Opponent Movement moment.
    public sealed class OpponentLeapsRequirement : LifeSimRequirement
    {
        public OpponentLeapsRequirement()
            : this(null)
        {
        }

        public OpponentLeapsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Leaps", Params)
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
            return ReactionContext.IsLeap && ReactionContext.StartsMoveAction;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentLeapsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
