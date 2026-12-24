using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike has a circumstance bonus to damage for each point of a condition of its target, as against a frightened foe. Runs at the Before Strike Damage moment.
    public sealed class StrikeDamagePerConditionValueEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Damage Per Condition Value";

        private string _ConditionName = "Frightened";
        private int _AmountPerValue = 1;

        public StrikeDamagePerConditionValueEffect()
            : base(Name, false)
        {
        }

        public StrikeDamagePerConditionValueEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _AmountPerValue = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_AmountPerValue);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveCondition TargetCondition = Params.BattleContext.Opponent.Combat.FindCondition(_ConditionName);
            if (TargetCondition == null)
            {
                return "Without the condition";
            }

            int Amount = _AmountPerValue * TargetCondition.Value;
            Params.BattleContext.Roll.RaiseCircumstanceDamageBonus(Amount);
            return "Circumstance bonus to damage +" + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDamagePerConditionValueEffect NewEffect = new StrikeDamagePerConditionValueEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._AmountPerValue = _AmountPerValue;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeDamagePerConditionValueEffect CopyEffect = (StrikeDamagePerConditionValueEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _AmountPerValue = CopyEffect._AmountPerValue;
        }

        #region Properties

        [Category("Damage")]
        [Description("Name of the condition of the target whose value counts.")]
        [DefaultValue("Frightened")]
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

        [Category("Damage")]
        [Description("Circumstance bonus to damage for each point of the value of the condition.")]
        [DefaultValue(1)]
        public int AmountPerValue
        {
            get
            {
                return _AmountPerValue;
            }
            set
            {
                _AmountPerValue = value;
            }
        }

        #endregion
    }
}
