using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature the spell affected becomes temporarily immune to it, whoever casts it: the spell no longer affects it. In an encounter, an immunity of 10 rounds
    // or less counts the creature's turns and ends with the encounter; a longer one counts hours of the world.
    public sealed class SpellTemporaryImmunityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Temporary Immunity";

        public enum DurationUnits : byte { Rounds, Minutes, Hours, Days, DailyPreparations }

        private DurationUnits _DurationUnit = DurationUnits.Minutes;
        private int _DurationValue = 1;
        private string _When = "";
        private bool _AtSpellEnd = false;
        private bool _IncludesSpellUser = false;

        public SpellTemporaryImmunityEffect()
            : base(Name, false)
        {
        }

        public SpellTemporaryImmunityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DurationUnit = (DurationUnits)BR.ReadByte();
            _DurationValue = BR.ReadInt32();
            _When = BR.ReadString();
            _AtSpellEnd = BR.ReadBoolean();
            _IncludesSpellUser = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_DurationUnit);
            BW.Write(_DurationValue);
            BW.Write(_When);
            BW.Write(_AtSpellEnd);
            BW.Write(_IncludesSpellUser);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellOutcomeRules Outcome = SpellCastContext.Outcome;
            Outcome.ImmunityKey = SpellOutcomeRules.GetImmunityKey(SpellCastContext.CastSpell);
            Outcome.ImmunityWhen = _When;
            Outcome.ImmunityAtSpellEnd = _AtSpellEnd;
            Outcome.ImmunityIncludesSpellUser = _IncludesSpellUser;
            Outcome.ImmunityRounds = 0;
            Outcome.ImmunityHours = 0d;
            switch (_DurationUnit)
            {
                case DurationUnits.Rounds:
                    Outcome.ImmunityRounds = _DurationValue;
                    break;

                case DurationUnits.Minutes:
                    Outcome.ImmunityRounds = _DurationValue * 10;
                    break;

                case DurationUnits.Hours:
                    Outcome.ImmunityHours = _DurationValue;
                    break;

                case DurationUnits.Days:
                    Outcome.ImmunityHours = _DurationValue * 24d;
                    break;

                case DurationUnits.DailyPreparations:
                    Outcome.ImmunityHours = double.PositiveInfinity;
                    break;
            }

            return "Temporary immunity";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTemporaryImmunityEffect NewEffect = new SpellTemporaryImmunityEffect(Params);
            NewEffect._DurationUnit = _DurationUnit;
            NewEffect._DurationValue = _DurationValue;
            NewEffect._When = _When;
            NewEffect._AtSpellEnd = _AtSpellEnd;
            NewEffect._IncludesSpellUser = _IncludesSpellUser;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTemporaryImmunityEffect CopyEffect = (SpellTemporaryImmunityEffect)Copy;
            _DurationUnit = CopyEffect._DurationUnit;
            _DurationValue = CopyEffect._DurationValue;
            _When = CopyEffect._When;
            _AtSpellEnd = CopyEffect._AtSpellEnd;
            _IncludesSpellUser = CopyEffect._IncludesSpellUser;
        }

        #region Properties

        [Category("Immunity")]
        [Description("The unit of the immunity's duration: Rounds, Minutes (10 rounds each), Hours, Days, or DailyPreparations until the creature's next ones.")]
        [DefaultValue(DurationUnits.Minutes)]
        public DurationUnits DurationUnit
        {
            get
            {
                return _DurationUnit;
            }
            set
            {
                _DurationUnit = value;
            }
        }

        [Category("Immunity")]
        [Description("How many units the immunity lasts. Not used until daily preparations.")]
        [DefaultValue(1)]
        public int DurationValue
        {
            get
            {
                return _DurationValue;
            }
            set
            {
                _DurationValue = value;
            }
        }

        [Category("Immunity")]
        [Description("The degree of the creature's save, or of the spell attack, that gives the immunity, such as Critical for a critical success. Empty for every degree.")]
        [DefaultValue("")]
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

        [Category("Immunity")]
        [Description("True when the creatures get the immunity once the spell ends for them rather than on their save, as a curse that can't be suffered again for 1 minute after it.")]
        [DefaultValue(false)]
        public bool AtSpellEnd
        {
            get
            {
                return _AtSpellEnd;
            }
            set
            {
                _AtSpellEnd = value;
            }
        }


        [Category("Immunity")]
        [Description("True when the spell user gets the immunity too, as both creatures a transposition swaps.")]
        [DefaultValue(false)]
        public bool IncludesSpellUser
        {
            get
            {
                return _IncludesSpellUser;
            }
            set
            {
                _IncludesSpellUser = value;
            }
        }

        #endregion
    }
}
