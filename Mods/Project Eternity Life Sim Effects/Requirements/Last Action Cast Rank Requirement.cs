using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the last thing its user did was to cast a spell other than a cantrip, of a rank between the two, that deals one of the types of damage when they are given.
    public sealed class LastActionCastRankRequirement : LifeSimRequirement
    {
        private int _MinimumRank = 1;
        private int _MaximumRank = 10;
        private string _DamageTypes = "";

        public LastActionCastRankRequirement()
            : this(null)
        {
        }

        public LastActionCastRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Last Action Cast Rank", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRank = BR.ReadInt32();
            _MaximumRank = BR.ReadInt32();
            _DamageTypes = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumRank);
            BW.Write(_MaximumRank);
            BW.Write(_DamageTypes);
        }

        public override bool CanActivatePassive()
        {
            CastRecord LastCast = Params.SpellCastContext.LastingSpell.SourceCastableSpell.Opening.LastCastRecord;
            if (LastCast == null || LastCast.IsCantrip || LastCast.CastRank < _MinimumRank || LastCast.CastRank > _MaximumRank)
            {
                return false;
            }

            if (_DamageTypes.Length == 0)
            {
                return true;
            }

            foreach (string DamageType in LastCast.ListDamageType)
            {
                if (DamageTypeGroups.CoversAny(_DamageTypes, DamageType))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            LastActionCastRankRequirement NewRequirement = new LastActionCastRankRequirement(Params);
            NewRequirement._MinimumRank = _MinimumRank;
            NewRequirement._MaximumRank = _MaximumRank;
            NewRequirement._DamageTypes = _DamageTypes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastActionCastRankRequirement CopyRequirement = (LastActionCastRankRequirement)Copy;
            _MinimumRank = CopyRequirement._MinimumRank;
            _MaximumRank = CopyRequirement._MaximumRank;
            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Spell")]
        [Description("Lowest rank the spell was cast at.")]
        [DefaultValue(1)]
        public int MinimumRank
        {
            get
            {
                return _MinimumRank;
            }

            set
            {
                _MinimumRank = value;
            }
        }

        [Category("Spell")]
        [Description("Highest rank the spell was cast at.")]
        [DefaultValue(10)]
        public int MaximumRank
        {
            get
            {
                return _MaximumRank;
            }

            set
            {
                _MaximumRank = value;
            }
        }

        [Category("Spell")]
        [Description("Damage types separated by |, such as Fire or Energy. Empty for any spell.")]
        [DefaultValue("")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        #endregion
    }
}
