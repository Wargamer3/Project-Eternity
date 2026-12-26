using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A treatment lowers the worst of some conditions of its patient on the degree of the check of the action. The effects of the same treatment work together, as one that only adds a
    // condition to the others or raises the amount.
    public sealed class SpellLowersConditionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lowers Conditions";

        private string _When = "Hit";
        private string _TreatmentName = "";
        private string _ConditionNames = "";
        private int _Amount = 1;
        private bool _LowersEach = false;
        private bool _OncePerDay = false;
        private bool _HelpsOnePatient = false;

        public SpellLowersConditionsEffect()
            : base(Name, false)
        {
        }

        public SpellLowersConditionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _TreatmentName = BR.ReadString();
            _ConditionNames = BR.ReadString();
            _Amount = BR.ReadInt32();
            _LowersEach = BR.ReadBoolean();
            _OncePerDay = BR.ReadBoolean();
            _HelpsOnePatient = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_TreatmentName);
            BW.Write(_ConditionNames);
            BW.Write(_Amount);
            BW.Write(_LowersEach);
            BW.Write(_OncePerDay);
            BW.Write(_HelpsOnePatient);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Treatment.ListConditionRelief.Add(new TreatmentConditionRelief(_When, _TreatmentName, _ConditionNames, _Amount, _LowersEach, _OncePerDay, _HelpsOnePatient));
            return _TreatmentName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellLowersConditionsEffect NewEffect = new SpellLowersConditionsEffect(Params);
            NewEffect._When = _When;
            NewEffect._TreatmentName = _TreatmentName;
            NewEffect._ConditionNames = _ConditionNames;
            NewEffect._Amount = _Amount;
            NewEffect._LowersEach = _LowersEach;
            NewEffect._OncePerDay = _OncePerDay;
            NewEffect._HelpsOnePatient = _HelpsOnePatient;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLowersConditionsEffect CopyEffect = (SpellLowersConditionsEffect)Copy;
            _When = CopyEffect._When;
            _TreatmentName = CopyEffect._TreatmentName;
            _ConditionNames = CopyEffect._ConditionNames;
            _Amount = CopyEffect._Amount;
            _LowersEach = CopyEffect._LowersEach;
            _OncePerDay = CopyEffect._OncePerDay;
            _HelpsOnePatient = CopyEffect._HelpsOnePatient;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The degrees of the check that lower it: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
        [DefaultValue("Hit")]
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

        [Category("Treatment")]
        [Description("The treatment it is part of, as Unusual Treatment.")]
        [DefaultValue("")]
        public string TreatmentName
        {
            get
            {
                return _TreatmentName;
            }

            set
            {
                _TreatmentName = value;
            }
        }

        [Category("Treatment")]
        [Description("The conditions, separated by |, as Clumsy|Enfeebled.")]
        [DefaultValue("")]
        public string ConditionNames
        {
            get
            {
                return _ConditionNames;
            }

            set
            {
                _ConditionNames = value;
            }
        }

        [Category("Treatment")]
        [Description("How much the value of the condition falls. The best amount of the treatment counts.")]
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

        [Category("Treatment")]
        [Description("Lowers each of the conditions instead of the worst one.")]
        [DefaultValue(false)]
        public bool LowersEach
        {
            get
            {
                return _LowersEach;
            }

            set
            {
                _LowersEach = value;
            }
        }

        [Category("Treatment")]
        [Description("A patient gets the treatment once a day.")]
        [DefaultValue(false)]
        public bool OncePerDay
        {
            get
            {
                return _OncePerDay;
            }

            set
            {
                _OncePerDay = value;
            }
        }

        [Category("Treatment")]
        [Description("Only one of the patients treated at once gets it.")]
        [DefaultValue(false)]
        public bool HelpsOnePatient
        {
            get
            {
                return _HelpsOnePatient;
            }

            set
            {
                _HelpsOnePatient = value;
            }
        }

        #endregion
    }
}
