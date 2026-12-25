using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // More slots for the spells of the character, whatever its class: a cantrip, or a spell of a rank below the highest it can cast at its level, as those a familiar keeps for
    // its master.
    public sealed class UnlockableOwnSpellSlots : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Own Spell Slots";

        private bool _IsCantrip = false;
        private int _RanksBelowHighest = 3;
        private int _Count = 1;

        public UnlockableOwnSpellSlots()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            CharacterCombat Combat = Params.Owner.Combat;
            if (!Combat.HasSlotSpellcastingSource())
            {
                return;
            }

            int Rank = 0;
            if (!_IsCantrip)
            {
                Rank = PracticeMath.CantripRank(Params.Owner.Level) - _RanksBelowHighest;
                if (Rank <= 0)
                {
                    return;
                }
            }

            Combat.AddSpellSlots(Combat.SlotSpellcastingSourceName, string.Empty, Rank, _Count);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_IsCantrip);
            BW.Write(_RanksBelowHighest);
            BW.Write(_Count);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableOwnSpellSlots NewUnlockable = new UnlockableOwnSpellSlots();
            NewUnlockable._IsCantrip = _IsCantrip;
            NewUnlockable._RanksBelowHighest = _RanksBelowHighest;
            NewUnlockable._Count = _Count;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableOwnSpellSlots NewUnlockable = new UnlockableOwnSpellSlots();
            NewUnlockable._IsCantrip = BR.ReadBoolean();
            NewUnlockable._RanksBelowHighest = BR.ReadInt32();
            NewUnlockable._Count = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Spell Slots")]
        [Description("The slots are for cantrips.")]
        [DefaultValue(false)]
        public bool IsCantrip
        {
            get
            {
                return _IsCantrip;
            }

            set
            {
                _IsCantrip = value;
            }
        }

        [Category("Spell Slots")]
        [Description("How many ranks below the highest rank a full spellcaster of the level casts the slots are. None while that is under 1.")]
        [DefaultValue(3)]
        public int RanksBelowHighest
        {
            get
            {
                return _RanksBelowHighest;
            }

            set
            {
                _RanksBelowHighest = value;
            }
        }

        [Category("Spell Slots")]
        [Description("How many slots.")]
        [DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        #endregion
    }
}
