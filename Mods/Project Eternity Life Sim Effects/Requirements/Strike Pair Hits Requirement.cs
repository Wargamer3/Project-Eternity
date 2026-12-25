using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the After Strike Pair moment, valid when enough of its Strikes hit.
    public sealed class StrikePairHitsRequirement : LifeSimRequirement
    {
        private int _MinimumHits = 1;
        private bool _NeedsCriticalHit = false;

        public StrikePairHitsRequirement()
            : this(null)
        {
        }

        public StrikePairHitsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Pair Hits", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumHits = BR.ReadInt32();
            _NeedsCriticalHit = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumHits);
            BW.Write(_NeedsCriticalHit);
        }

        public override bool CanActivatePassive()
        {
            LifeSimStrikePairContext StrikePairContext = Params.StrikePairContext;
            return StrikePairContext.HitCount >= _MinimumHits && (!_NeedsCriticalHit || StrikePairContext.HasCriticalHit);
        }

        public override BaseSkillRequirement Copy()
        {
            StrikePairHitsRequirement NewRequirement = new StrikePairHitsRequirement(Params);
            NewRequirement._MinimumHits = _MinimumHits;
            NewRequirement._NeedsCriticalHit = _NeedsCriticalHit;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikePairHitsRequirement CopyRequirement = (StrikePairHitsRequirement)Copy;
            _MinimumHits = CopyRequirement._MinimumHits;
            _NeedsCriticalHit = CopyRequirement._NeedsCriticalHit;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many of the two Strikes must hit.")]
        [DefaultValue(1)]
        public int MinimumHits
        {
            get
            {
                return _MinimumHits;
            }
            set
            {
                _MinimumHits = value;
            }
        }

        [Category("Strike")]
        [Description("One of the hits must be a critical one.")]
        [DefaultValue(false)]
        public bool NeedsCriticalHit
        {
            get
            {
                return _NeedsCriticalHit;
            }
            set
            {
                _NeedsCriticalHit = value;
            }
        }

        #endregion
    }
}
