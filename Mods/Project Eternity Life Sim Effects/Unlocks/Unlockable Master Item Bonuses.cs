using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A companion that has the item bonuses of its master: those its level gives under the rules of the world, and those of its items to skills and Perception. It keeps its
    // own when they are higher.
    public sealed class UnlockableMasterItemBonuses : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Master Item Bonuses";

        public UnlockableMasterItemBonuses()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.AutomaticBonuses.CopyFrom(Params.Owner.Combat.Owner.AutomaticBonuses);
            Params.Owner.MasterStatistics.SharesItemBonuses = true;
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableMasterItemBonuses NewUnlockable = new UnlockableMasterItemBonuses();
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableMasterItemBonuses NewUnlockable = new UnlockableMasterItemBonuses();
            return NewUnlockable;
        }
    }
}
