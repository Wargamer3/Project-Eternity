using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Misfortune on the creature's next rolls of the kinds listed, on a degree of its save, as an ill omen: it rolls twice and keeps the worse, the first time only or
    // each time while the condition lasts.
    public sealed class SpellRollMisfortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Roll Misfortune";

        private string _ConditionName = "";
        private string _When = "Failure";
        private string _Rolls = "Attack,Skill";
        private bool _EndsOnUse = true;
        private string _Clock = "SourceStart";
        private int _Rounds = 1;

        public SpellRollMisfortuneEffect()
            : base(Name, false)
        {
        }

        public SpellRollMisfortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _When = BR.ReadString();
            _Rolls = BR.ReadString();
            _EndsOnUse = BR.ReadBoolean();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_When);
            BW.Write(_Rolls);
            BW.Write(_EndsOnUse);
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
            RollCondition MisfortuneCondition = new RollCondition();
            MisfortuneCondition.Name = _ConditionName;
            MisfortuneCondition.When = _When;
            MisfortuneCondition.Misfortune = _Rolls;
            MisfortuneCondition.MisfortuneLasts = !_EndsOnUse;
            MisfortuneCondition.Clock = _Clock;
            MisfortuneCondition.Rounds = _Rounds;
            MisfortuneCondition.OriginSpell = SpellCastContext.LastingSpell;
            SpellCastContext.ListCondition.Add(MisfortuneCondition);

            return "Misfortune on rolls";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRollMisfortuneEffect NewEffect = new SpellRollMisfortuneEffect(Params);

            NewEffect._ConditionName = _ConditionName;
            NewEffect._When = _When;
            NewEffect._Rolls = _Rolls;
            NewEffect._EndsOnUse = _EndsOnUse;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRollMisfortuneEffect CopyEffect = (SpellRollMisfortuneEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
            _When = CopyEffect._When;
            _Rolls = CopyEffect._Rolls;
            _EndsOnUse = CopyEffect._EndsOnUse;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Misfortune")]
        [Description("The name of the condition, as the creature's conditions show it.")]
        [DefaultValue("")]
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

        [Category("Misfortune")]
        [Description("The degree that gives it: Success, FailureOnly, Failure (both failures), CriticalFailure or Always.")]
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

        [Category("Misfortune")]
        [Description("The rolls, separated by commas: Attack, Perception, Skill for any skill, or a skill such as Athletics.")]
        [DefaultValue("Attack,Skill")]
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

        [Category("Misfortune")]
        [Description("True when only the creature's next such roll has misfortune.")]
        [DefaultValue(true)]
        public bool EndsOnUse
        {
            get
            {
                return _EndsOnUse;
            }
            set
            {
                _EndsOnUse = value;
            }
        }

        [Category("Misfortune")]
        [Description("The clock of the condition, as a spell condition's.")]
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

        [Category("Misfortune")]
        [Description("The rounds it lasts.")]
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

        #endregion
    }
}
