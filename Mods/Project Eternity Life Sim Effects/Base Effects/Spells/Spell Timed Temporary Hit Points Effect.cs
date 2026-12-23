using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a creature temporary Hit Points for a time of their own on the degree of a result, as 8 for 1 minute. Runs at any moment of the spell.
    public sealed class SpellTimedTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Timed Temporary Hit Points";

        private int _Flat = 5;
        private int _FlatPerHeighten = 0;
        private string _When = "Always";
        private bool _GoesToSpellUser = false;
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.CreatureTurnEnd;
        private int _TurnCount = 1;
        private bool _EndsWithSpell = false;

        public SpellTimedTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellTimedTemporaryHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Flat = BR.ReadInt32();
            _FlatPerHeighten = BR.ReadInt32();
            _When = BR.ReadString();
            _GoesToSpellUser = BR.ReadBoolean();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
            _EndsWithSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Flat);
            BW.Write(_FlatPerHeighten);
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
            int Amount = _Flat + _FlatPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.Outcome.TimedOutcome.ListHitPoints.Add(new SpellTimedHitPoints(_When, _GoesToSpellUser, _ClockEnd, _TurnCount, Amount, _EndsWithSpell));
            return "Timed temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTimedTemporaryHitPointsEffect NewEffect = new SpellTimedTemporaryHitPointsEffect(Params);
            NewEffect._Flat = _Flat;
            NewEffect._FlatPerHeighten = _FlatPerHeighten;
            NewEffect._When = _When;
            NewEffect._GoesToSpellUser = _GoesToSpellUser;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            NewEffect._EndsWithSpell = _EndsWithSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTimedTemporaryHitPointsEffect CopyEffect = (SpellTimedTemporaryHitPointsEffect)Copy;
            _Flat = CopyEffect._Flat;
            _FlatPerHeighten = CopyEffect._FlatPerHeighten;
            _When = CopyEffect._When;
            _GoesToSpellUser = CopyEffect._GoesToSpellUser;
            _ClockEnd = CopyEffect._ClockEnd;
            _TurnCount = CopyEffect._TurnCount;
            _EndsWithSpell = CopyEffect._EndsWithSpell;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("How many it gains.")]
        [DefaultValue(5)]
        public int Flat
        {
            get
            {
                return _Flat;
            }
            set
            {
                _Flat = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("How many more for each heightening of the spell.")]
        [DefaultValue(0)]
        public int FlatPerHeighten
        {
            get
            {
                return _FlatPerHeighten;
            }
            set
            {
                _FlatPerHeighten = value;
            }
        }

        [Category("Result")]
        [Description("The degrees at which they are given, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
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

        [Category("Creature")]
        [Description("They go to the spell user instead of the creature the moment acts on.")]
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
        [Description("When it ends: with the spell, at the start or the end of the turns of the creature that gets it, at the end of its next turn, at the start of the spell user's turns, or with the turn in progress.")]
        [DefaultValue(SpellClock.ClockEnds.CreatureTurnEnd)]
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
        [Description("How many of these turns it lasts, as 10 for 1 minute.")]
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
        [Description("It also ends when the spell does.")]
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
