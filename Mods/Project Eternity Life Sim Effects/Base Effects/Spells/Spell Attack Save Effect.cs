using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a degree of its attack roll, the target of the spell attempts a save or gets a condition, as a critical hit that can knock it down.
    public sealed class SpellAttackSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Save";

        private string _When = "Critical";
        private string _SaveName = "Fortitude";
        private string _FailedWhen = "Failure";
        private string _ConditionName = "Prone";
        private int _Value = 1;
        private string _Clock = "";
        private int _Rounds = 0;

        public SpellAttackSaveEffect()
            : base(Name, false)
        {
        }

        public SpellAttackSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _SaveName = BR.ReadString();
            _FailedWhen = BR.ReadString();
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_SaveName);
            BW.Write(_FailedWhen);
            BW.Write(_ConditionName);
            BW.Write(_Value);
            BW.Write(_Clock);
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = _ConditionName;
            GivenCondition.Value = _Value;
            GivenCondition.When = _FailedWhen;
            GivenCondition.Clock = _Clock;
            GivenCondition.Rounds = _Rounds;
            GivenCondition.SourceDifficulty = SpellCastContext.DifficultyClass;
            GivenCondition.OriginSpell = SpellCastContext.LastingSpell;
            SpellCastContext.Outcome.ListAttackSave.Add(new SpellAttackSave(_When, _SaveName, SpellCastContext.DifficultyClass, GivenCondition));
            return _SaveName + " or " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackSaveEffect NewEffect = new SpellAttackSaveEffect(Params);
            NewEffect._When = _When;
            NewEffect._SaveName = _SaveName;
            NewEffect._FailedWhen = _FailedWhen;
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackSaveEffect CopyEffect = (SpellAttackSaveEffect)Copy;
            _When = CopyEffect._When;
            _SaveName = CopyEffect._SaveName;
            _FailedWhen = CopyEffect._FailedWhen;
            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Attack")]
        [Description("The degree of the attack roll, or several separated by |: Hit, Critical.")]
        [DefaultValue("Critical")]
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

        [Category("Save")]
        [Description("Fortitude, Reflex or Will.")]
        [DefaultValue("Fortitude")]
        public string SaveName
        {
            get
            {
                return _SaveName;
            }
            set
            {
                _SaveName = value;
            }
        }

        [Category("Save")]
        [Description("The degree of the save that gives the condition, or several separated by |.")]
        [DefaultValue("Failure")]
        public string FailedWhen
        {
            get
            {
                return _FailedWhen;
            }
            set
            {
                _FailedWhen = value;
            }
        }

        [Category("Condition")]
        [Description("The condition it gets.")]
        [DefaultValue("Prone")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        [Category("Condition")]
        [Description("The value of the condition.")]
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

        [Category("Condition")]
        [Description("What counts its rounds down, as for the Spell Condition effect. Empty for a condition without rounds or for the end of its own turns.")]
        [DefaultValue("")]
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

        [Category("Condition")]
        [Description("How many rounds it lasts. 0 for as long as the condition does by itself.")]
        [DefaultValue(0)]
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

        #endregion
    }
}
