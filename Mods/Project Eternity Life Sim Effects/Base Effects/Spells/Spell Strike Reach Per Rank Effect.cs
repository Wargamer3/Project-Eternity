using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last Strike of the spell reaches farther for each rank the spell is cast at. Runs right after Life Sim Spell Strike.
    public sealed class SpellStrikeReachPerRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Reach Per Rank";

        private int _FeetPerRank = 5;

        public SpellStrikeReachPerRankEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeReachPerRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FeetPerRank = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FeetPerRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.ListStrike.Count > 0)
            {
                SpellCastContext.ListStrike[SpellCastContext.ListStrike.Count - 1].ReachBonusFeet += _FeetPerRank * SpellCastContext.CastRank;
            }

            return "Longer reach";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeReachPerRankEffect NewEffect = new SpellStrikeReachPerRankEffect(Params);
            NewEffect._FeetPerRank = _FeetPerRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeReachPerRankEffect CopyEffect = (SpellStrikeReachPerRankEffect)Copy;
            _FeetPerRank = CopyEffect._FeetPerRank;
        }

        #region Properties

        [Category("Strike")]
        [Description("How much farther it reaches for each rank, in feet.")]
        [DefaultValue(5)]
        public int FeetPerRank
        {
            get
            {
                return _FeetPerRank;
            }

            set
            {
                _FeetPerRank = value;
            }
        }

        #endregion
    }
}
