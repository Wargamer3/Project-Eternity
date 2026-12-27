using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True while the character casts one of its innate spells from the pool, for what a feat adds to its own spells and not to the same spells of a class.
    public sealed class SpellCastInnatePoolRequirement : LifeSimRequirement
    {
        private string _PoolName = "";
        private bool _Excluded = false;

        public SpellCastInnatePoolRequirement()
            : this(null)
        {
        }

        public SpellCastInnatePoolRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Innate Pool", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PoolName = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_PoolName);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            CastableSpell SourceSpell = Params.SpellCastContext.LastingSpell.SourceCastableSpell;
            return string.Equals(SourceSpell.GetInnatePoolName(), _PoolName, StringComparison.OrdinalIgnoreCase) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastInnatePoolRequirement NewRequirement = new SpellCastInnatePoolRequirement(Params);
            NewRequirement._PoolName = _PoolName;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastInnatePoolRequirement CopyRequirement = (SpellCastInnatePoolRequirement)Copy;
            _PoolName = CopyRequirement._PoolName;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Spell")]
        [Description("The name of the pool, as its Innate Spell Pool unlockable gives it.")]
        [DefaultValue("")]
        public string PoolName
        {
            get
            {
                return _PoolName;
            }

            set
            {
                _PoolName = value;
            }
        }

        [Category("Spell")]
        [Description("True for a spell cast any other way.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
