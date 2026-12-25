using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell makes its target weak to damage types, by the degree of its save or of the spell attack, for as long as its clock says. The weakness is a condition
    // named after the spell, whose value is the weakness: the highest of two such weaknesses applies.
    public sealed class SpellWeaknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weakness";

        private string _When = "Failure";
        private string _DamageTypes = "Fire";
        private int _Amount = 1;
        private int _AmountPerHeighten = 0;
        private string _Clock = "SourceStart";
        private int _Rounds = 1;
        private int _LevelDivisor = 0;

        public SpellWeaknessEffect()
            : base(Name, false)
        {
        }

        public SpellWeaknessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _AmountPerHeighten = BR.ReadInt32();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
            _LevelDivisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write(_AmountPerHeighten);
            BW.Write(_Clock);
            BW.Write(_Rounds);
            BW.Write(_LevelDivisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            RollCondition WeaknessCondition = new RollCondition();
            WeaknessCondition.Name = SpellCastContext.CastSpell.Name + " weakness";
            if (SpellCastContext.Choice.Length > 0)
            {
                // Several options of the spell can each give one.
                WeaknessCondition.Name = SpellCastContext.CastSpell.Name + " weakness (" + _DamageTypes.ToLowerInvariant() + ")";
            }

            WeaknessCondition.Value = _Amount + _AmountPerHeighten * SpellCastContext.HeightenSteps;
            if (_LevelDivisor > 0)
            {
                WeaknessCondition.Value += SpellCastContext.LastingSpell.SpellUser.Level / _LevelDivisor;
            }

            WeaknessCondition.WeaknessTypes = _DamageTypes;
            WeaknessCondition.When = _When;
            WeaknessCondition.Clock = _Clock;
            WeaknessCondition.Rounds = SpellConditionEffect.GetCountedRounds(_Clock, _Rounds, SpellCastContext.LastingSpell.SpellUser);
            WeaknessCondition.OriginSpell = SpellCastContext.LastingSpell;
            if (_Clock == "Spell")
            {
                WeaknessCondition.SourceSpell = SpellCastContext.LastingSpell;
                SpellCastContext.LastingSpell.HoldsConditions = true;
            }

            SpellCastContext.ListCondition.Add(WeaknessCondition);
            return WeaknessCondition.Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellWeaknessEffect NewEffect = new SpellWeaknessEffect(Params);
            NewEffect._When = _When;
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._AmountPerHeighten = _AmountPerHeighten;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;
            NewEffect._LevelDivisor = _LevelDivisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWeaknessEffect CopyEffect = (SpellWeaknessEffect)Copy;
            _When = CopyEffect._When;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _AmountPerHeighten = CopyEffect._AmountPerHeighten;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
            _LevelDivisor = CopyEffect._LevelDivisor;
        }

        #region Properties

        [Category("Weakness")]
        [Description("Save degree that gives it: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure. Spell attack: Hit or Critical. Always: any degree.")]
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

        [Category("Weakness")]
        [Description("The damage types or materials the target becomes weak to, separated by commas, such as Fire,Slashing.")]
        [DefaultValue("Fire")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Weakness")]
        [Description("The weakness the target gains.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [Category("Weakness")]
        [Description("How much the weakness grows each time the spell is heightened by its interval.")]
        [DefaultValue(0)]
        public int AmountPerHeighten
        {
            get
            {
                return _AmountPerHeighten;
            }
            set
            {
                _AmountPerHeighten = value;
            }
        }

        [Category("Duration")]
        [Description("SourceStart/SourceEnd: spell user's turns. Start/End: target's turns. Spell: until the spell ends. Persistent: while the spell's persistent damage of that degree lasts. Empty with 0 rounds: no end.")]
        [DefaultValue("SourceStart")]
        public string Clock
        {
            get
            {
                return _Clock;
            }
            set
            {
                _Clock = value;
            }
        }

        [Category("Duration")]
        [Description("How many rounds of the clock the weakness lasts, as 1 for \"until the start of your next turn\" or 10 for 1 minute.")]
        [DefaultValue(1)]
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

        [Category("Weakness")]
        [Description("Adds the spell user's level divided by this, rounded down: 1 for its level, 2 for half of it. 0 for nothing.")]
        [DefaultValue(0)]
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

        #endregion
    }
}
