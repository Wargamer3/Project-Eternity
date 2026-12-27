using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a creature temporary Hit Points equal to the level of the spell user, a part of it or several times it, for a time of their own on the degree of a result. Runs
    // at any moment of the spell.
    public sealed class SpellTimedLevelHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Timed Level Hit Points";

        private int _Multiplier = 1;
        private int _LevelDivisor = 1;
        private bool _RoundsUp = false;
        private string _When = "Always";
        private bool _GoesToSpellUser = false;
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.CreatureTurnStart;
        private int _TurnCount = 1;
        private bool _EndsWithSpell = false;

        public SpellTimedLevelHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellTimedLevelHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Multiplier = BR.ReadInt32();
            _LevelDivisor = BR.ReadInt32();
            _RoundsUp = BR.ReadBoolean();
            _When = BR.ReadString();
            _GoesToSpellUser = BR.ReadBoolean();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
            _EndsWithSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Multiplier);
            BW.Write(_LevelDivisor);
            BW.Write(_RoundsUp);
            BW.Write(_When);
            BW.Write(_GoesToSpellUser);
            BW.Write((byte)_ClockEnd);
            BW.Write(_TurnCount);
            BW.Write(_EndsWithSpell);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int CountedLevels = _Multiplier * SpellCastContext.LastingSpell.SpellUser.Level;
            if (_RoundsUp)
            {
                CountedLevels += _LevelDivisor - 1;
            }

            int Amount = CountedLevels / _LevelDivisor;
            SpellCastContext.Outcome.TimedOutcome.ListHitPoints.Add(new SpellTimedHitPoints(_When, _GoesToSpellUser, _ClockEnd, _TurnCount, Amount, _EndsWithSpell));
            return Amount + " timed temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTimedLevelHitPointsEffect NewEffect = new SpellTimedLevelHitPointsEffect(Params);
            NewEffect._Multiplier = _Multiplier;
            NewEffect._LevelDivisor = _LevelDivisor;
            NewEffect._RoundsUp = _RoundsUp;
            NewEffect._When = _When;
            NewEffect._GoesToSpellUser = _GoesToSpellUser;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            NewEffect._EndsWithSpell = _EndsWithSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTimedLevelHitPointsEffect CopyEffect = (SpellTimedLevelHitPointsEffect)Copy;
            _Multiplier = CopyEffect._Multiplier;
            _LevelDivisor = CopyEffect._LevelDivisor;
            _RoundsUp = CopyEffect._RoundsUp;
            _When = CopyEffect._When;
            _GoesToSpellUser = CopyEffect._GoesToSpellUser;
            _ClockEnd = CopyEffect._ClockEnd;
            _TurnCount = CopyEffect._TurnCount;
            _EndsWithSpell = CopyEffect._EndsWithSpell;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("How many times the level is counted.")]
        [DefaultValue(1)]
        public int Multiplier
        {
            get
            {
                return _Multiplier;
            }

            set
            {
                _Multiplier = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("How many levels give one Hit Point, as 2 for half the level.")]
        [DefaultValue(1)]
        public int LevelDivisor
        {
            get
            {
                return _LevelDivisor;
            }

            set
            {
                _LevelDivisor = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("True when what is left of the division counts for 1 more.")]
        [DefaultValue(false)]
        public bool RoundsUp
        {
            get
            {
                return _RoundsUp;
            }

            set
            {
                _RoundsUp = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("The result that gives them: Always, Success, Critical, Hit for both, Failure or CriticalFailure.")]
        [DefaultValue("Always")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("True when the spell user gets them instead of the creature the spell reaches.")]
        [DefaultValue(false)]
        public bool GoesToSpellUser
        {
            get
            {
                return _GoesToSpellUser;
            }

            set
            {
                _GoesToSpellUser = value;
            }
        }

        [Category("Duration")]
        [Description("What ends them: the start or the end of a turn of the creature, the start of a turn of the spell user, the end of the turn in progress, or the end of the spell.")]
        [DefaultValue(SpellClock.ClockEnds.CreatureTurnStart)]
        public SpellClock.ClockEnds ClockEnd
        {
            get
            {
                return _ClockEnd;
            }

            set
            {
                _ClockEnd = value;
            }
        }

        [Category("Duration")]
        [Description("How many of these turns they last.")]
        [DefaultValue(1)]
        public int TurnCount
        {
            get
            {
                return _TurnCount;
            }

            set
            {
                _TurnCount = value;
            }
        }

        [Category("Duration")]
        [Description("True when they also end with the spell.")]
        [DefaultValue(false)]
        public bool EndsWithSpell
        {
            get
            {
                return _EndsWithSpell;
            }

            set
            {
                _EndsWithSpell = value;
            }
        }

        #endregion
    }
}
