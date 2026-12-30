using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell its user casts now comes from one of the sources. Read at the Spell User Casts Spell moment.
    public sealed class CastingSpellKindRequirement : LifeSimRequirement
    {
        private string _Kinds = "Slot";

        public CastingSpellKindRequirement()
            : this(null)
        {
        }

        public CastingSpellKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Casting Spell Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kinds = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Kinds);
        }

        public override bool CanActivatePassive()
        {
            CastableSpell CastingSpell = Params.SpellCastContext.CastingSpellContext.LastingSpell.SourceCastableSpell;
            return Array.IndexOf(_Kinds.Split('|', StringSplitOptions.TrimEntries), CastingSpell.GetCastKind().ToString()) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            CastingSpellKindRequirement NewRequirement = new CastingSpellKindRequirement(Params);
            NewRequirement._Kinds = _Kinds;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CastingSpellKindRequirement CopyRequirement = (CastingSpellKindRequirement)Copy;
            _Kinds = CopyRequirement._Kinds;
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

        #endregion
    }
}
