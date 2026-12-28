using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One change to a zone where the grass has its own look: the zone before and after. Null before for a new one, and null after for a deleted one.
    internal sealed class MeadowZoneEdit : WorldEdit
    {
        MeadowZone Before;
        MeadowZone After;
        int Index;

        public MeadowZoneEdit(MeadowZone Before, MeadowZone After)
            : base("grass zone")
        {
            this.Before = Before;
            this.After = After;
            Index = WorldStream.Slot.Meadows.ListZone.Count;
        }

        internal override bool Switch()
        {
            List<MeadowZone> ListZone = WorldStream.Slot.Meadows.ListZone;
            if (Before != null)
            {
                Index = ListZone.IndexOf(Before);
                if (Index < 0)
                {
                    return false;
                }

                ListZone.RemoveAt(Index);
            }

            if (After != null)
            {
                ListZone.Insert(Math.Min(Index, ListZone.Count), After);
            }

            WorldStream.Slot.Meadows.NoteChange();
            WorldStream.Slot.LooksNeedSave = true;
            MeadowZone Replaced = Before;
            Before = After;
            After = Replaced;
            return true;
        }
    }
}
