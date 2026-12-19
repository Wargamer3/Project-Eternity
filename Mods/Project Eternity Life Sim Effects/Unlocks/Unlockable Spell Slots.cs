using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Daily spell slots of one rank for a source of spells, such as the three 1st-rank slots of a 1st-level sorcerer
    // or the 1st-rank slot of Basic Wizard Spellcasting. They count only for the source the character casts its slot spells from.
    // Slots of a spell list hold only its spells, such as the curriculum slot of an arcane school or the heal spells of a healing font.
    public class UnlockableSpellSlots : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Spell Slots";

        private string _SourceName = "";
        private int _Rank = 1;
        private int _Count = 1;
        private string _SpellListName = "";
        private bool _AtHighestRank = false;

        public UnlockableSpellSlots()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            if (_AtHighestRank)
            {
                Params.Owner.Combat.AddHighestRankSpellSlots(_SourceName, _SpellListName, _Count);
            }
            else
            {
                Params.Owner.Combat.AddSpellSlots(_SourceName, _SpellListName, _Rank, _Count);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SourceName);
            BW.Write(_Rank);
            BW.Write(_Count);
            BW.Write(_SpellListName);
            BW.Write(_AtHighestRank);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSpellSlots { _SourceName = _SourceName, _Rank = _Rank, _Count = _Count, _SpellListName = _SpellListName, _AtHighestRank = _AtHighestRank };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableSpellSlots LoadedItem = new UnlockableSpellSlots();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._Rank = BR.ReadInt32();
            LoadedItem._Count = BR.ReadInt32();
            LoadedItem._SpellListName = BR.ReadString();
            LoadedItem._AtHighestRank = BR.ReadBoolean();
            return LoadedItem;
        }

        #region Properties

        [Category("Spell Slots")]
        [Description("Name of the source the slots belong to, such as Sorcerer Spellcasting, as a Spellcasting unlockable names it.")]
        [DefaultValue("")]
        public string SourceName
        {
            get
            {
                return _SourceName;
            }

            set
            {
                _SourceName = value;
            }
        }

        [Category("Spell Slots")]
        [Description("Rank of the slots, from 1 to 10, or 0 for the cantrips a prepared caster prepares each day. Ignored when the slots are at the highest rank.")]
        [DefaultValue(1)]
        public int Rank
        {
            get
            {
                return _Rank;
            }

            set
            {
                _Rank = value;
            }
        }

        [Category("Spell Slots")]
        [Description("Number of slots of this rank added to those the character has every day.")]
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

        [Category("Spell Slots")]
        [Description("Name of the spell list whose spells alone can use the slots, as a Spell List unlockable names it. Empty lets any spell use them.")]
        [DefaultValue("")]
        public string SpellListName
        {
            get
            {
                return _SpellListName;
            }

            set
            {
                _SpellListName = value;
            }
        }

        [Category("Spell Slots")]
        [Description("Puts the slots at the highest rank of the source's slots any spell can use, such as the slots of a divine font. They follow that rank as the character gains levels.")]
        [DefaultValue(false)]
        public bool AtHighestRank
        {
            get
            {
                return _AtHighestRank;
            }

            set
            {
                _AtHighestRank = value;
            }
        }

        #endregion
    }
}
