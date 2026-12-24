using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spell leaves its user with once everything it did is over: one of its lasting spells ends, and it gets a condition. Runs at the Spell Cast moment.
    public sealed class SpellUserAftermathEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Aftermath";

        private string _EndedSpellPath = "";
        private string _ConditionName = "";
        private int _Value = 1;
        private int _Rounds = 0;
        private string _Clock = "Rounds";

        public SpellUserAftermathEffect()
            : base(Name, false)
        {
        }

        public SpellUserAftermathEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EndedSpellPath = BR.ReadString();
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
            _Rounds = BR.ReadInt32();
            _Clock = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_EndedSpellPath);
            BW.Write(_ConditionName);
            BW.Write(_Value);
            BW.Write(_Rounds);
            BW.Write(_Clock);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellUserAftermath Aftermath = Params.SpellCastContext.Aftermath;
            if (_EndedSpellPath.Length > 0)
            {
                Aftermath.ListEndedSpellPath.Add(_EndedSpellPath);
            }

            if (_ConditionName.Length > 0)
            {
                RollCondition LeftCondition = new RollCondition();
                LeftCondition.Name = _ConditionName;
                LeftCondition.Value = _Value;
                LeftCondition.When = "Always";
                LeftCondition.Clock = _Clock;
                LeftCondition.Rounds = _Rounds;
                Aftermath.ListCondition.Add(LeftCondition);
            }

            return "Aftermath";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserAftermathEffect NewEffect = new SpellUserAftermathEffect(Params);
            NewEffect._EndedSpellPath = _EndedSpellPath;
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            NewEffect._Rounds = _Rounds;
            NewEffect._Clock = _Clock;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserAftermathEffect CopyEffect = (SpellUserAftermathEffect)Copy;
            _EndedSpellPath = CopyEffect._EndedSpellPath;
            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
            _Rounds = CopyEffect._Rounds;
            _Clock = CopyEffect._Clock;
        }

        #region Properties

        [Category("Spell")]
        [Description("The lasting spell or action of its user that ends, relative to Life Sim/Spells. Empty for none.")]
        [DefaultValue("")]
        public string EndedSpellPath
        {
            get
            {
                return _EndedSpellPath;
            }
            set
            {
                _EndedSpellPath = value;
            }
        }

        [Category("Condition")]
        [Description("The condition its user gets. Empty for none.")]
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
        [Description("How many rounds the condition lasts.")]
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

        [Category("Condition")]
        [Description("When the rounds of the condition go down: Rounds at the end of the turns of the spell user, Start at the start of them.")]
        [DefaultValue("Rounds")]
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

        #endregion
    }
}
