using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user gains temporary Hit Points for each rank of the spell that triggered this one, and as many again are divided among the allies that spell reached. For
    // a reaction to a spell of its own. Added at the Spell Cast moment.
    public sealed class SpellSharesHitPointsOfRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shares Hit Points Of Rank";

        private int _HitPointsPerRank = 2;
        private int _Rounds = 10;

        public SpellSharesHitPointsOfRankEffect()
            : base(Name, false)
        {
        }

        public SpellSharesHitPointsOfRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPointsPerRank = BR.ReadInt32();
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPointsPerRank);
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.ListFollowUp.Add(new SpellSharedHitPointsFollowUp(_HitPointsPerRank, _Rounds));
            return "Shares temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSharesHitPointsOfRankEffect NewEffect = new SpellSharesHitPointsOfRankEffect(Params);
            NewEffect._HitPointsPerRank = _HitPointsPerRank;
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSharesHitPointsOfRankEffect CopyEffect = (SpellSharesHitPointsOfRankEffect)Copy;
            _HitPointsPerRank = CopyEffect._HitPointsPerRank;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("The temporary Hit Points for each rank.")]
        [DefaultValue(2)]
        public int HitPointsPerRank
        {
            get
            {
                return _HitPointsPerRank;
            }

            set
            {
                _HitPointsPerRank = value;
            }
        }

        [Category("Hit Points")]
        [Description("How many rounds they last.")]
        [DefaultValue(10)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }

            set
            {
                _Rounds = value;
            }
        }

        #endregion
    }
}
