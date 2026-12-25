using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the character a spell of the domain its feat was taken for, the subject of the feat: the first one of the domain, or its advanced one.
    public class UnlockableDomainSpell : UnlcokableItemType
    {
        public enum DomainSpells { Initial, Advanced }

        public const string UnlockableTypeName = "Domain Spell";

        private DomainSpells _DomainSpell = DomainSpells.Initial;
        private string _SourceName = "";
        // The spell of the last domain read, so it is loaded once.
        private string LoadedDomainPath;
        private Spell GrantedSpell;

        public UnlockableDomainSpell()
            : base(UnlockableTypeName)
        {
            LoadedDomainPath = string.Empty;
        }

        public override void Unlock()
        {
            string DomainPath = Params.UnlockingFeatSubject;
            if (DomainPath.Length == 0)
            {
                return;
            }

            if (GrantedSpell == null || LoadedDomainPath != DomainPath)
            {
                Domain GrantedDomain = Domain.GetDomain(DomainPath);
                LoadedDomainPath = DomainPath;
                if (_DomainSpell == DomainSpells.Initial)
                {
                    GrantedSpell = new Spell(GrantedDomain.DomainSpellRelativePath);
                }
                else
                {
                    GrantedSpell = new Spell(GrantedDomain.AdvancedDomainSpellRelativePath);
                }
            }

            Params.Owner.Spells.Learn(GrantedSpell, _SourceName, 0);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_DomainSpell);
            BW.Write(_SourceName);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableDomainSpell { _DomainSpell = _DomainSpell, _SourceName = _SourceName };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableDomainSpell { _DomainSpell = (DomainSpells)BR.ReadByte(), _SourceName = BR.ReadString() };
        }

        #region Properties

        [Category("Domain Spell")]
        [Description("Which spell of the domain the character gains: its first one, or its advanced one. The domain is the subject the feat was taken for.")]
        [DefaultValue(DomainSpells.Initial)]
        public DomainSpells DomainSpell
        {
            get
            {
                return _DomainSpell;
            }

            set
            {
                _DomainSpell = value;
                GrantedSpell = null;
            }
        }

        [Category("Domain Spell")]
        [Description("The source the character casts the spell from, as a Spellcasting unlockable names it, such as Champion Devotion. Empty for the source it casts its slot spells from.")]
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

        #endregion
    }
}
