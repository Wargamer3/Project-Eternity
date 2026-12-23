using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a creature a typed bonus, or a penalty when negative, for a time of its own on the degree of a result, as +1 to attack rolls for 1 round. Runs at any moment of the
    // spell, whose own bonuses last as long as it does (Spell Modifier).
    public sealed class SpellTimedModifierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Timed Modifier";

        private string _Kind = "Status";
        private int _Value = 1;
        private int _ValuePerHeighten = 0;
        private string _Rolls = "Attack";
        private bool _CheckedSkillOnly = false;
        private string _When = "Always";
        private bool _GoesToSpellUser = false;
        private bool _OnlyAgainstCreature = false;
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.CreatureTurnEnd;
        private int _TurnCount = 1;
        private bool _EndsWithSpell = false;

        public SpellTimedModifierEffect()
            : base(Name, false)
        {
        }

        public SpellTimedModifierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _ValuePerHeighten = BR.ReadInt32();
            _Rolls = BR.ReadString();
            _CheckedSkillOnly = BR.ReadBoolean();
            _When = BR.ReadString();
            _GoesToSpellUser = BR.ReadBoolean();
            _OnlyAgainstCreature = BR.ReadBoolean();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
            _EndsWithSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_ValuePerHeighten);
            BW.Write(_Rolls);
            BW.Write(_CheckedSkillOnly);
            BW.Write(_When);
            BW.Write(_GoesToSpellUser);
            BW.Write(_OnlyAgainstCreature);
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
            string ChangedRolls = _Rolls;
            if (_CheckedSkillOnly)
            {
                ChangedRolls = SpellCastContext.Trigger.Check.SkillName;
            }

            ActiveSpellModifier Modifier = new ActiveSpellModifier(_Kind, _Value + _ValuePerHeighten * SpellCastContext.HeightenSteps, ChangedRolls);
            SpellCastContext.Outcome.TimedOutcome.ListModifier.Add(new SpellTimedModifier(_When, _GoesToSpellUser, _ClockEnd, _TurnCount, Modifier, _OnlyAgainstCreature, _EndsWithSpell));
            return "Timed modifier";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTimedModifierEffect NewEffect = new SpellTimedModifierEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._ValuePerHeighten = _ValuePerHeighten;
            NewEffect._Rolls = _Rolls;
            NewEffect._CheckedSkillOnly = _CheckedSkillOnly;
            NewEffect._When = _When;
            NewEffect._GoesToSpellUser = _GoesToSpellUser;
            NewEffect._OnlyAgainstCreature = _OnlyAgainstCreature;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            NewEffect._EndsWithSpell = _EndsWithSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTimedModifierEffect CopyEffect = (SpellTimedModifierEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _ValuePerHeighten = CopyEffect._ValuePerHeighten;
            _Rolls = CopyEffect._Rolls;
            _CheckedSkillOnly = CopyEffect._CheckedSkillOnly;
            _When = CopyEffect._When;
            _GoesToSpellUser = CopyEffect._GoesToSpellUser;
            _OnlyAgainstCreature = CopyEffect._OnlyAgainstCreature;
            _ClockEnd = CopyEffect._ClockEnd;
            _TurnCount = CopyEffect._TurnCount;
            _EndsWithSpell = CopyEffect._EndsWithSpell;
        }

        #region Properties

        [Category("Modifier")]
        [Description("Status, Circumstance or Item.")]
        [DefaultValue("Status")]
        public string Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Modifier")]
        [Description("The bonus, or the penalty when negative.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        [Category("Modifier")]
        [Description("What each heightening of the spell adds to it.")]
        [DefaultValue(0)]
        public int ValuePerHeighten
        {
            get
            {
                return _ValuePerHeighten;
            }
            set
            {
                _ValuePerHeighten = value;
            }
        }

        [Category("Modifier")]
        [Description("The rolls it changes, separated by commas, as Attack,Damage or AC. Skill for every skill, Save for every save.")]
        [DefaultValue("Attack")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }
            set
            {
                _Rolls = value;
            }
        }

        [Category("Modifier")]
        [Description("It changes only the skill of the check that brought the moment about, instead of the rolls.")]
        [DefaultValue(false)]
        public bool CheckedSkillOnly
        {
            get
            {
                return _CheckedSkillOnly;
            }
            set
            {
                _CheckedSkillOnly = value;
            }
        }

        [Category("Result")]
        [Description("The degrees at which it is given, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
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

        [Category("Modifier")]
        [Description("It counts only against the creature the moment acts on, as a ward against one foe. With Goes To Spell User.")]
        [DefaultValue(false)]
        public bool OnlyAgainstCreature
        {
            get
            {
                return _OnlyAgainstCreature;
            }
            set
            {
                _OnlyAgainstCreature = value;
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
