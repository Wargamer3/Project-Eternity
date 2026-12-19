using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the degree of its result, the target falls a distance where it stands, as through a portal under it or launched into the air, and may arrest the fall:
    // against the spell DC or DC 15, or not at all, its damage doubled or not. Two falls at the same degree add up, as the extra distance of a heightened version.
    public sealed class SpellFallEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Fall";

        private string _When = "Failure";
        private int _FallFeet = 10;
        private bool _ArrestAgainstSpellDC = false;
        private bool _CanArrest = true;
        private bool _DoublesDamage = false;

        public SpellFallEffect()
            : base(Name, false)
        {
        }

        public SpellFallEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _FallFeet = BR.ReadInt32();
            _ArrestAgainstSpellDC = BR.ReadBoolean();
            _CanArrest = BR.ReadBoolean();
            _DoublesDamage = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_FallFeet);
            BW.Write(_ArrestAgainstSpellDC);
            BW.Write(_CanArrest);
            BW.Write(_DoublesDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int Difficulty = FallArrest.DefaultDifficulty;
            if (_ArrestAgainstSpellDC)
            {
                Difficulty = Params.SpellCastContext.DifficultyClass;
            }

            int DamageMultiplier = 1;
            if (_DoublesDamage)
            {
                DamageMultiplier = 2;
            }

            Params.SpellCastContext.Outcome.AddFall(_When, _FallFeet, new FallArrest(Difficulty, _CanArrest, DamageMultiplier));
            return "Falls " + _FallFeet + " feet on " + _When;
        }

        protected override BaseEffect DoCopy()
        {
            SpellFallEffect NewEffect = new SpellFallEffect(Params);
            NewEffect._When = _When;
            NewEffect._FallFeet = _FallFeet;
            NewEffect._ArrestAgainstSpellDC = _ArrestAgainstSpellDC;
            NewEffect._CanArrest = _CanArrest;
            NewEffect._DoublesDamage = _DoublesDamage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellFallEffect CopyEffect = (SpellFallEffect)Copy;
            _When = CopyEffect._When;
            _FallFeet = CopyEffect._FallFeet;
            _ArrestAgainstSpellDC = CopyEffect._ArrestAgainstSpellDC;
            _CanArrest = CopyEffect._CanArrest;
            _DoublesDamage = CopyEffect._DoublesDamage;
        }

        #region Properties

        [Category("Fall")]
        [Description("The degree of the result that makes the target fall: Critical, Success, FailureOnly, Failure (both failures), CriticalFailure, Hit or Always.")]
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

        [Category("Fall")]
        [Description("The distance the target falls, in feet.")]
        [DefaultValue(10)]
        public int FallFeet
        {
            get
            {
                return _FallFeet;
            }
            set
            {
                _FallFeet = value;
            }
        }

        [Category("Fall")]
        [Description("True when the DC to Arrest a Fall is the spell DC rather than 15.")]
        [DefaultValue(false)]
        public bool ArrestAgainstSpellDC
        {
            get
            {
                return _ArrestAgainstSpellDC;
            }
            set
            {
                _ArrestAgainstSpellDC = value;
            }
        }

        [Category("Fall")]
        [Description("False when the target can't Arrest a Fall.")]
        [DefaultValue(true)]
        public bool CanArrest
        {
            get
            {
                return _CanArrest;
            }
            set
            {
                _CanArrest = value;
            }
        }

        [Category("Fall")]
        [Description("True when the fall damage is doubled.")]
        [DefaultValue(false)]
        public bool DoublesDamage
        {
            get
            {
                return _DoublesDamage;
            }
            set
            {
                _DoublesDamage = value;
            }
        }

        #endregion
    }
}
