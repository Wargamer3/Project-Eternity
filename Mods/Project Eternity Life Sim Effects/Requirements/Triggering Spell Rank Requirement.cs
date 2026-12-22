using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // For a reaction spell, valid when the spell that triggered it is cast at a rank no higher than the maximum, or than the rank the reaction is cast at.
    public sealed class TriggeringSpellRankRequirement : LifeSimRequirement
    {
        private int _MaximumRank = 9;
        private bool _AtMostReactionRank = false;

        public TriggeringSpellRankRequirement()
            : this(null)
        {
        }

        public TriggeringSpellRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Rank", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumRank = BR.ReadInt32();
            _AtMostReactionRank = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MaximumRank);
            BW.Write(_AtMostReactionRank);
        }

        public override bool CanActivatePassive()
        {
            int MaximumRank = _MaximumRank;
            if (_AtMostReactionRank)
            {
                MaximumRank = Params.SpellCastContext.CastRank;
            }

            return Params.SpellCastContext.Trigger.Spell.CastRank <= MaximumRank;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellRankRequirement NewRequirement = new TriggeringSpellRankRequirement(Params);

            NewRequirement._MaximumRank = _MaximumRank;
            NewRequirement._AtMostReactionRank = _AtMostReactionRank;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellRankRequirement CopyRequirement = (TriggeringSpellRankRequirement)Copy;

            _MaximumRank = CopyRequirement._MaximumRank;
            _AtMostReactionRank = CopyRequirement._AtMostReactionRank;
        }

        #region Properties

        [Category("Spell")]
        [Description("The highest rank the triggering spell can have. Ignored when AtMostReactionRank.")]
        [DefaultValue(9)]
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
        [Description("True when the triggering spell's rank can't be higher than the rank the reaction spell is cast at.")]
        [DefaultValue(false)]
        public bool AtMostReactionRank
        {
            get
            {
                return _AtMostReactionRank;
            }
            set
            {
                _AtMostReactionRank = value;
            }
        }

        #endregion
    }
}
