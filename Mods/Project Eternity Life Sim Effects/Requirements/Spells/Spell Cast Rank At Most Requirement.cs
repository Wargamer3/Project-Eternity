using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell is cast at this rank or lower, as a wall whose metal changes at each rank: with Spell Cast Rank, an activation for one rank only.
    public sealed class SpellCastRankAtMostRequirement : LifeSimRequirement
    {
        private int _MaximumRank = 10;

        public SpellCastRankAtMostRequirement()
            : this(null)
        {
        }

        public SpellCastRankAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Rank At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumRank = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MaximumRank);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.CastRank <= _MaximumRank;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastRankAtMostRequirement NewRequirement = new SpellCastRankAtMostRequirement(Params);

            NewRequirement._MaximumRank = _MaximumRank;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastRankAtMostRequirement CopyRequirement = (SpellCastRankAtMostRequirement)Copy;

            _MaximumRank = CopyRequirement._MaximumRank;
        }

        #region Properties

        [Category("Spell")]
        [Description("The highest rank the spell is cast at for the activation.")]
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

        #endregion
    }
}
