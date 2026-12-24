using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target of the spell, or its user for a spell without a target, leaves a zone behind it as it moves on the ground of its own will: the spaces it leaves become difficult
    // terrain, or burn. Its skills act on it as on another zone. Added after the effect that sets the duration of the spell.
    public sealed class SpellTrailZoneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Trail Zone";

        private int _TrailRounds = 0;
        private int _StretchRounds = 0;
        private bool _FollowsSpellMovesOnly = false;
        private int _HeightFeet = 5;
        private bool _ConcealsAcross = false;
        private int _DifficultTerrain = 0;
        private SpellZone.EntryLimits _EntryLimit = SpellZone.EntryLimits.OncePerRound;

        public SpellTrailZoneEffect()
            : base(Name, false)
        {
        }

        public SpellTrailZoneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TrailRounds = BR.ReadInt32();
            _StretchRounds = BR.ReadInt32();
            _FollowsSpellMovesOnly = BR.ReadBoolean();
            _HeightFeet = BR.ReadInt32();
            _ConcealsAcross = BR.ReadBoolean();
            _DifficultTerrain = BR.ReadInt32();
            _EntryLimit = (SpellZone.EntryLimits)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TrailRounds);
            BW.Write(_StretchRounds);
            BW.Write(_FollowsSpellMovesOnly);
            BW.Write(_HeightFeet);
            BW.Write(_ConcealsAcross);
            BW.Write(_DifficultTerrain);
            BW.Write((byte)_EntryLimit);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter Walker = SpellCastContext.Target;
            if (SpellCastContext.CastSpell.TargetType == Spell.TargetTypes.None)
            {
                Walker = Params.BattleContext.Self;
            }

            // The cast is checked before its target is chosen.
            if (Walker == null)
            {
                return "Trail";
            }

            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            SpellZoneTrail Trail = new SpellZoneTrail(Walker, _TrailRounds, LastingSpell.RoundsLeft, _StretchRounds, _FollowsSpellMovesOnly, _HeightFeet, _ConcealsAcross);
            LastingSpell.ListZone.Add(new SpellZone(LastingSpell, Trail, new SpellZoneRules(_DifficultTerrain, false, false, _EntryLimit, false)));
            return "Trail";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTrailZoneEffect NewEffect = new SpellTrailZoneEffect(Params);

            NewEffect._TrailRounds = _TrailRounds;
            NewEffect._StretchRounds = _StretchRounds;
            NewEffect._FollowsSpellMovesOnly = _FollowsSpellMovesOnly;
            NewEffect._HeightFeet = _HeightFeet;
            NewEffect._ConcealsAcross = _ConcealsAcross;
            NewEffect._DifficultTerrain = _DifficultTerrain;
            NewEffect._EntryLimit = _EntryLimit;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTrailZoneEffect CopyEffect = (SpellTrailZoneEffect)Copy;

            _TrailRounds = CopyEffect._TrailRounds;
            _StretchRounds = CopyEffect._StretchRounds;
            _FollowsSpellMovesOnly = CopyEffect._FollowsSpellMovesOnly;
            _HeightFeet = CopyEffect._HeightFeet;
            _ConcealsAcross = CopyEffect._ConcealsAcross;
            _DifficultTerrain = CopyEffect._DifficultTerrain;
            _EntryLimit = CopyEffect._EntryLimit;
        }

        #region Properties

        [Category("Trail")]
        [Description("How many rounds the creature leaves the trail for. 0 for the trail of its first Stride only.")]
        [DefaultValue(0)]
        public int TrailRounds
        {
            get
            {
                return _TrailRounds;
            }
            set
            {
                _TrailRounds = value;
            }
        }

        [Category("Trail")]
        [Description("How many turns of the spell user each part of the trail stays, as 1 for until the start of its next turn. 0 for as long as the spell.")]
        [DefaultValue(0)]
        public int StretchRounds
        {
            get
            {
                return _StretchRounds;
            }
            set
            {
                _StretchRounds = value;
            }
        }

        [Category("Trail")]
        [Description("True when the creature leaves the trail only during the moves that are part of the spell (Spell Move).")]
        [DefaultValue(false)]
        public bool FollowsSpellMovesOnly
        {
            get
            {
                return _FollowsSpellMovesOnly;
            }
            set
            {
                _FollowsSpellMovesOnly = value;
            }
        }

        [Category("Trail")]
        [Description("How high the trail stands, in feet.")]
        [DefaultValue(5)]
        public int HeightFeet
        {
            get
            {
                return _HeightFeet;
            }
            set
            {
                _HeightFeet = value;
            }
        }

        [Category("Trail")]
        [Description("The trail conceals the creatures on one side of it from those on the other, as flames.")]
        [DefaultValue(false)]
        public bool ConcealsAcross
        {
            get
            {
                return _ConcealsAcross;
            }
            set
            {
                _ConcealsAcross = value;
            }
        }

        [Category("Trail")]
        [Description("The extra feet a creature spends for each foot it moves on the trail: 1 for difficult terrain, 2 for greater difficult terrain.")]
        [DefaultValue(0)]
        public int DifficultTerrain
        {
            get
            {
                return _DifficultTerrain;
            }
            set
            {
                _DifficultTerrain = value;
            }
        }

        [Category("Trail")]
        [Description("How often entering the trail acts on a creature: once per round, once per move action, or each time.")]
        [DefaultValue(SpellZone.EntryLimits.OncePerRound)]
        public SpellZone.EntryLimits EntryLimit
        {
            get
            {
                return _EntryLimit;
            }
            set
            {
                _EntryLimit = value;
            }
        }

        #endregion
    }
}
