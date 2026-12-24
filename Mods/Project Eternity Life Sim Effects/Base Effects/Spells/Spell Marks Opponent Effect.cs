using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Marks the opponent of the moment, on the degree of the result of the creature the moment acts on, as an attacker the target of the spell saves against. The other skills of the
    // spell read the mark (Spell Creature Mark).
    public sealed class SpellMarksOpponentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Marks Opponent";

        private string _MarkName = "Marked";
        private string _When = "Always";
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.SpellEnd;
        private int _TurnCount = 1;

        public SpellMarksOpponentEffect()
            : base(Name, false)
        {
        }

        public SpellMarksOpponentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MarkName = BR.ReadString();
            _When = BR.ReadString();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MarkName);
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
            SpellCreatureMark OpponentMark = new SpellCreatureMark(_When, false, _ClockEnd, _TurnCount, _MarkName, false, false, Params.BattleContext.Opponent);
            Params.SpellCastContext.Outcome.TimedOutcome.ListMark.Add(OpponentMark);
            return "Opponent marked";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMarksOpponentEffect NewEffect = new SpellMarksOpponentEffect(Params);
            NewEffect._MarkName = _MarkName;
            NewEffect._When = _When;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMarksOpponentEffect CopyEffect = (SpellMarksOpponentEffect)Copy;
            _MarkName = CopyEffect._MarkName;
            _When = CopyEffect._When;
            _ClockEnd = CopyEffect._ClockEnd;
            _TurnCount = CopyEffect._TurnCount;
        }

        #region Properties

        [Category("Mark")]
        [Description("The name the Spell Creature Mark requirement asks for.")]
        [DefaultValue("Marked")]
        public string MarkName
        {
            get
            {
                return _MarkName;
            }
            set
            {
                _MarkName = value;
            }
        }

        [Category("Result")]
        [Description("The degrees at which the mark is given, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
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

        [Category("Duration")]
        [Description("When it ends: with the spell, at the start or the end of the turns of the creature that gets it, at the end of its next turn, at the start of the spell user's turns, or with the turn in progress.")]
        [DefaultValue(SpellClock.ClockEnds.SpellEnd)]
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
