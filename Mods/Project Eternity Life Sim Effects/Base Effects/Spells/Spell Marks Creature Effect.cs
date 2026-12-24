using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Marks a creature for a time on the degree of a result. The mark does nothing by itself: the other skills of the spell read it (Spell Creature Mark), as a creature its flash
    // already blinded this turn.
    public sealed class SpellMarksCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Marks Creature";

        private string _MarkName = "Marked";
        private string _When = "Always";
        private bool _GoesToSpellUser = false;
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.CreatureTurnEnd;
        private int _TurnCount = 1;

        public SpellMarksCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellMarksCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MarkName = BR.ReadString();
            _When = BR.ReadString();
            _GoesToSpellUser = BR.ReadBoolean();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MarkName);
            BW.Write(_When);
            BW.Write(_GoesToSpellUser);
            BW.Write((byte)_ClockEnd);
            BW.Write(_TurnCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.TimedOutcome.ListMark.Add(new SpellCreatureMark(_When, _GoesToSpellUser, _ClockEnd, _TurnCount, _MarkName, false, false, null));
            return "Creature marked";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMarksCreatureEffect NewEffect = new SpellMarksCreatureEffect(Params);
            NewEffect._MarkName = _MarkName;
            NewEffect._When = _When;
            NewEffect._GoesToSpellUser = _GoesToSpellUser;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMarksCreatureEffect CopyEffect = (SpellMarksCreatureEffect)Copy;
            _MarkName = CopyEffect._MarkName;
            _When = CopyEffect._When;
            _GoesToSpellUser = CopyEffect._GoesToSpellUser;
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

        [Category("Creature")]
        [Description("It goes to the spell user instead of the creature the moment acts on.")]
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

        #endregion
    }
}
