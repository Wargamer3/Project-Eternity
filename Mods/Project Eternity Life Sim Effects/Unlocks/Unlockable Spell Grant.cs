using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a spell to the character from one of its sources, such as the focus spell a feat teaches or the spell a bloodline adds to the repertoire at a rank.
    // Without a path, a repeatable feat gives the spell it was taken for, its subject, such as each warden spell of Initiate Warden.
    public class UnlockableSpellGrant : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Spell Grant";

        private string _SpellPath = "";
        private string _SourceName = "";
        private int _Rank = 0;
        private bool _PsiCantrip = false;
        private Spell GrantedSpell;

        public UnlockableSpellGrant()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            string GrantedSpellPath = _SpellPath;
            if (GrantedSpellPath.Length == 0)
            {
                GrantedSpellPath = Params.UnlockingFeatSubject;
            }

            if (GrantedSpellPath.Length == 0)
            {
                return;
            }

            if (GrantedSpell == null || GrantedSpell.RelativePath != GrantedSpellPath)
            {
                GrantedSpell = new Spell(GrantedSpellPath);
            }

            Params.Owner.Spells.Learn(GrantedSpell, _SourceName, _Rank);
            if (_PsiCantrip)
            {
                Params.Owner.Spells.MakePsiCantrip(GrantedSpellPath, _SourceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_SourceName);
            BW.Write(_Rank);
            BW.Write(_PsiCantrip);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSpellGrant { _SpellPath = _SpellPath, _SourceName = _SourceName, _Rank = _Rank, _PsiCantrip = _PsiCantrip };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSpellGrant { _SpellPath = BR.ReadString(), _SourceName = BR.ReadString(), _Rank = BR.ReadInt32(), _PsiCantrip = BR.ReadBoolean() };
        }

        #region Properties

        [Category("Spell Grant")]
        [Description("Spell path relative to Life Sim/Spells, without the file extension. Empty for the spell the feat was taken for, its subject.")]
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
                GrantedSpell = null;
            }
        }

        [Category("Spell Grant")]
        [Description("The source the character casts the spell from, as a Spellcasting unlockable names it, such as Qi Spells. Empty for the source it casts its slot spells from.")]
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

        [Category("Spell Grant")]
        [Description("Rank the spell is added to a repertoire at, cast only with slots of that rank unless it is a signature spell. 0 for a spell known without a rank, such as a cantrip or a focus spell.")]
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

        [Category("Spell Grant")]
        [Description("The spell is one of the character's psi cantrips: it can amp it for 1 Focus Point, and it gains what its skills give a psi cantrip, such as a longer range.")]
        [DefaultValue(false)]
        public bool PsiCantrip
        {
            get
            {
                return _PsiCantrip;
            }

            set
            {
                _PsiCantrip = value;
            }
        }

        #endregion
    }
}
