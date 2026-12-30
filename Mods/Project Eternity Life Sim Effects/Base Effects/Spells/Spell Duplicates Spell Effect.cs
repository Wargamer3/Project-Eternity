using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell stands in for another common one its user chooses as it casts it, with the options and the targets of that one. Added at the Spell Cast moment.
    public sealed class SpellDuplicatesSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Duplicates Spell";

        private int _OwnTraditionRank = 9;
        private int _OtherRank = 7;
        private string _AISpellPaths = "";

        public SpellDuplicatesSpellEffect()
            : base(Name, false)
        {
        }

        public SpellDuplicatesSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OwnTraditionRank = BR.ReadInt32();
            _OtherRank = BR.ReadInt32();
            _AISpellPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OwnTraditionRank);
            BW.Write(_OtherRank);
            BW.Write(_AISpellPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Duplication = new SpellDuplication(_OwnTraditionRank, _OtherRank, _AISpellPaths);
            return "Duplicates a spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDuplicatesSpellEffect NewEffect = new SpellDuplicatesSpellEffect(Params);
            NewEffect._OwnTraditionRank = _OwnTraditionRank;
            NewEffect._OtherRank = _OtherRank;
            NewEffect._AISpellPaths = _AISpellPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDuplicatesSpellEffect CopyEffect = (SpellDuplicatesSpellEffect)Copy;
            _OwnTraditionRank = CopyEffect._OwnTraditionRank;
            _OtherRank = CopyEffect._OtherRank;
            _AISpellPaths = CopyEffect._AISpellPaths;
        }

        #region Properties

        [Category("Duplicate")]
        [Description("The rank of the duplicate, and the highest rank of the spells offered, for those of the tradition the spell is cast from.")]
        [DefaultValue(9)]
        public int OwnTraditionRank
        {
            get
            {
                return _OwnTraditionRank;
            }

            set
            {
                _OwnTraditionRank = value;
            }
        }

        [Category("Duplicate")]
        [Description("The same for the spells of the other traditions.")]
        [DefaultValue(7)]
        public int OtherRank
        {
            get
            {
                return _OtherRank;
            }

            set
            {
                _OtherRank = value;
            }
        }

        [Category("AI")]
        [Description("Paths of the spells the computer picks from, relative to Life Sim/Spells, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string AISpellPaths
        {
            get
            {
                return _AISpellPaths;
            }

            set
            {
                _AISpellPaths = value;
            }
        }

        #endregion
    }
}
