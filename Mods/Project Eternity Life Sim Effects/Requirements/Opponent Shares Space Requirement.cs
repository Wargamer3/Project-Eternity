using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character and the opponent are in the same space, as a swarm and one it crawls over.
    public sealed class OpponentSharesSpaceRequirement : LifeSimRequirement
    {
        public OpponentSharesSpaceRequirement()
            : this(null)
        {
        }

        public OpponentSharesSpaceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Shares Space", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return SpaceSharing.IsTogether(Params.BattleContext.Self, Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentSharesSpaceRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
