using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A companion that knows what its master does: it has the master's rank in each skill and lore, with its own attributes, unless its own rank is higher.
    public sealed class UnlockableMasterSkillRanks : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Master Skill Ranks";

        public UnlockableMasterSkillRanks()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.MasterStatistics.SharesSkillRanks = true;
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableMasterSkillRanks NewUnlockable = new UnlockableMasterSkillRanks();
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableMasterSkillRanks NewUnlockable = new UnlockableMasterSkillRanks();
            return NewUnlockable;
        }
    }
}
