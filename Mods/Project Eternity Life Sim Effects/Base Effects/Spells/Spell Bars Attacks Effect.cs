using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of its save, the creature can't attack the creatures the spell affects for a time, as one that a sanctuary turned away.
    public sealed class SpellBarsAttacksEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Bars Attacks";

        private string _When = "Failure";
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.CreatureTurnEnd;
        private int _TurnCount = 1;

        public SpellBarsAttacksEffect()
            : base(Name, false)
        {
        }

        public SpellBarsAttacksEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write((byte)_ClockEnd);
            BW.Write(_TurnCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.TimedOutcome.ListMark.Add(new SpellCreatureMark(_When, false, _ClockEnd, _TurnCount, "Barred", false, true, null));
            return "Attacks barred";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarsAttacksEffect NewEffect = new SpellBarsAttacksEffect(Params);
            NewEffect._When = _When;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarsAttacksEffect CopyEffect = (SpellBarsAttacksEffect)Copy;
            _When = CopyEffect._When;
            _ClockEnd = CopyEffect._ClockEnd;
            _TurnCount = CopyEffect._TurnCount;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which it is barred, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
        [DefaultValue("Failure")]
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

        #endregion
    }
}
