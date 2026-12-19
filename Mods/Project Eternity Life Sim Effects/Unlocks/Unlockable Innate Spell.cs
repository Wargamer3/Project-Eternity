using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the character an innate spell, such as the spell of a heritage cast once per day: it is cast without slots or Focus Points, at a fixed rank,
    // a number of times a day.
    public class UnlockableInnateSpell : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Innate Spell";

        private string _SpellPath = "";
        private string _SourceName = "";
        private int _Rank = 0;
        private int _UsesPerDay = 1;
        private Spell GrantedSpell;

        public UnlockableInnateSpell()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            if (GrantedSpell == null || GrantedSpell.RelativePath != _SpellPath)
            {
                GrantedSpell = new Spell(_SpellPath);
            }

            Params.Owner.Spells.LearnInnate(GrantedSpell, _SourceName, _Rank, _UsesPerDay);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_SourceName);
            BW.Write(_Rank);
            BW.Write(_UsesPerDay);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableInnateSpell NewItem = new UnlockableInnateSpell();
            NewItem._SpellPath = _SpellPath;
            NewItem._SourceName = _SourceName;
            NewItem._Rank = _Rank;
            NewItem._UsesPerDay = _UsesPerDay;
            return NewItem;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableInnateSpell LoadedItem = new UnlockableInnateSpell();
            LoadedItem._SpellPath = BR.ReadString();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._Rank = BR.ReadInt32();
            LoadedItem._UsesPerDay = BR.ReadInt32();
            return LoadedItem;
        }

        #region Properties

        [Category("Innate Spell")]
        [Description("Spell path relative to Life Sim/Spells, without the file extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        [Category("Innate Spell")]
        [Description("Source the spell is cast from, as a Spellcasting unlockable names it, such as Innate Primal Spells: its tradition and attribute.")]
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

        [Category("Innate Spell")]
        [Description("Rank the spell is cast at. 0 casts a cantrip heightened to half the level rounded up and another spell at its own rank.")]
        [DefaultValue(0)]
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

        [Category("Innate Spell")]
        [Description("How many times a day the spell can be cast, again after the daily preparations. 0 for a spell cast at will.")]
        [DefaultValue(1)]
        public int UsesPerDay
        {
            get
            {
                return _UsesPerDay;
            }

            set
            {
                _UsesPerDay = value;
            }
        }

        #endregion
    }
}
