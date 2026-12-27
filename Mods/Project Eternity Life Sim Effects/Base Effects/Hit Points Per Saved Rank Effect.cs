using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character gains temporary Hit Points for each rank of the spell it saved against, or for its own level against another magic. Runs at the Save Result moment.
    public sealed class HitPointsPerSavedRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Hit Points Per Saved Rank";

        private int _HitPointsPerRank = 2;

        public HitPointsPerSavedRankEffect()
            : base(Name, false)
        {
        }

        public HitPointsPerSavedRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPointsPerRank = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPointsPerRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Defender = Params.BattleContext.Self;
            SaveEffect Effect = Params.SaveContext.Save.Effect;
            int Amount = Defender.Level;
            if (Effect.Spell != null)
            {
                Amount = _HitPointsPerRank * Effect.Spell.CastRank;
            }

            Params.BattleContext.Fight.OfferTemporaryHitPoints(Defender, Amount, "the magic it resisted", false);
            return Amount + " temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            HitPointsPerSavedRankEffect NewEffect = new HitPointsPerSavedRankEffect(Params);
            NewEffect._HitPointsPerRank = _HitPointsPerRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HitPointsPerSavedRankEffect CopyEffect = (HitPointsPerSavedRankEffect)Copy;
            _HitPointsPerRank = CopyEffect._HitPointsPerRank;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("How many for each rank.")]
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

        #endregion
    }
}
