using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the last thing the user of the action did was to cast a spell one of the ways: from a spell slot, as a cantrip, with a Focus Point, as an innate spell, from
    // an item or through another spell.
    public sealed class LastActionCastKindRequirement : LifeSimRequirement
    {
        private string _Kinds = "Slot";
        private bool _Excluded = false;

        public LastActionCastKindRequirement()
            : this(null)
        {
        }

        public LastActionCastKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Last Action Cast Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kinds = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Kinds);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            CastableSpell LastCast = Params.SpellCastContext.LastingSpell.SourceCastableSpell.Opening.FollowedCast;
            if (LastCast == null)
            {
                return false;
            }

            return Array.IndexOf(_Kinds.Split('|', StringSplitOptions.TrimEntries), LastCast.GetCastKind().ToString()) >= 0 == !_Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            LastActionCastKindRequirement NewRequirement = new LastActionCastKindRequirement(Params);
            NewRequirement._Kinds = _Kinds;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastActionCastKindRequirement CopyRequirement = (LastActionCastKindRequirement)Copy;
            _Kinds = CopyRequirement._Kinds;
            _Excluded = CopyRequirement._Excluded;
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
        [Description("Valid after a spell cast any other way instead.")]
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
