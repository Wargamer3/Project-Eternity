using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell is cast one of the ways, from the source when one is given: from a spell slot, as a cantrip, with a Focus Point, as an
    // innate spell, from an item or through another spell.
    public sealed class ShapedSpellKindRequirement : LifeSimRequirement
    {
        private string _Kinds = "Slot";
        private string _SourceName = "";

        public ShapedSpellKindRequirement()
            : this(null)
        {
        }

        public ShapedSpellKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kinds = BR.ReadString();
            _SourceName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Kinds);
            BW.Write(_SourceName);
        }

        public override bool CanActivatePassive()
        {
            CastableSpell ShapedCast = Params.SpellCastContext.LastingSpell.SourceCastableSpell;
            if (_SourceName.Length > 0 && !string.Equals(ShapedCast.GetSourceName(), _SourceName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return Array.IndexOf(_Kinds.Split('|', StringSplitOptions.TrimEntries), ShapedCast.GetCastKind().ToString()) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellKindRequirement NewRequirement = new ShapedSpellKindRequirement(Params);
            NewRequirement._Kinds = _Kinds;
            NewRequirement._SourceName = _SourceName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellKindRequirement CopyRequirement = (ShapedSpellKindRequirement)Copy;
            _Kinds = CopyRequirement._Kinds;
            _SourceName = CopyRequirement._SourceName;
        }

        #region Properties

        [Category("Spell")]
        [Description("Slot, Cantrip, Focus, Innate, Item or Granted, separated by |.")]
        [DefaultValue("Slot")]
        public string Kinds
        {
            get
            {
                return _Kinds;
            }

            set
            {
                _Kinds = value;
            }
        }

        [Category("Spell")]
        [Description("The name of the spellcasting the spell comes from, such as Sorcerer Spellcasting. Empty for any.")]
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
