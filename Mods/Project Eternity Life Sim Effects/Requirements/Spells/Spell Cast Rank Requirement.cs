using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the spell being cast is cast at this rank or higher, such as a bonus that increases when the spell is heightened to a fixed rank.
    public sealed class SpellCastRankRequirement : LifeSimRequirement
    {
        private int _MinimumRank = 1;

        public SpellCastRankRequirement()
            : this(null)
        {
        }

        public SpellCastRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Rank", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRank = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumRank);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.CastRank >= _MinimumRank;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastRankRequirement NewRequirement = new SpellCastRankRequirement(Params);
            NewRequirement._MinimumRank = _MinimumRank;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastRankRequirement CopyRequirement = (SpellCastRankRequirement)Copy;
            _MinimumRank = CopyRequirement._MinimumRank;
        }

        #region Properties

        [Category("Spell")]
        [Description("Lowest rank the spell must be cast at.")]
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

        #endregion
    }
}
