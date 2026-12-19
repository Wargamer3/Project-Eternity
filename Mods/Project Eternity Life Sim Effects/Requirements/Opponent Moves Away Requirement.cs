using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a hostile opponent starts a move: the character can oppose a contest to it when it moves away within its reach.
    public sealed class OpponentMovesAwayRequirement : LifeSimRequirement
    {
        public OpponentMovesAwayRequirement()
            : this(null)
        {
        }

        public OpponentMovesAwayRequirement(LifeSimCharacterParams Params)
            : base(OpponentMovesAwayRequirementName, Params)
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
            OpponentMovesAwayRequirement NewRequirement = new OpponentMovesAwayRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
