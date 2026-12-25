using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A companion whose spells and actions are as hard to resist and hit as well as the spells of its master: it has the master's spell DC and spell attack modifier.
    public sealed class UnlockableMasterSpellcasting : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Master Spellcasting";

        public UnlockableMasterSpellcasting()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.MasterStatistics.SharesSpellcasting = true;
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableMasterSpellcasting NewUnlockable = new UnlockableMasterSpellcasting();
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableMasterSpellcasting NewUnlockable = new UnlockableMasterSpellcasting();
            return NewUnlockable;
        }
    }
}
