using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike deals more damage, a circumstance bonus, for each point of the values of some conditions of the attacker, as pain that feeds its fury. Runs before the
    // damage of the Strike (Before Strike Damage).
    public sealed class StrikeDamagePerOwnConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Damage Per Own Condition";

        private string _ConditionNames = "Wounded";
        private int _AmountPerValue = 1;

        public StrikeDamagePerOwnConditionEffect()
            : base(Name, false)
        {
        }

        public StrikeDamagePerOwnConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionNames = BR.ReadString();
            _AmountPerValue = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionNames);
            BW.Write(_AmountPerValue);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int ValueTotal = 0;
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            foreach (string ConditionName in _ConditionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ActiveCondition OwnCondition = Combat.FindCondition(ConditionName);
                if (OwnCondition != null)
                {
                    ValueTotal += OwnCondition.Value;
                }
            }

            Params.BattleContext.Roll.RaiseCircumstanceDamageBonus(ValueTotal * _AmountPerValue);
            return "Circumstance bonus to damage +" + ValueTotal * _AmountPerValue;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDamagePerOwnConditionEffect NewEffect = new StrikeDamagePerOwnConditionEffect(Params);
            NewEffect._ConditionNames = _ConditionNames;
            NewEffect._AmountPerValue = _AmountPerValue;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeDamagePerOwnConditionEffect CopyEffect = (StrikeDamagePerOwnConditionEffect)Copy;
            _ConditionNames = CopyEffect._ConditionNames;
            _AmountPerValue = CopyEffect._AmountPerValue;
        }

        #region Properties

        [Category("Damage")]
        [Description("The names of the conditions, separated by |, whose values are added up.")]
        [DefaultValue("Wounded")]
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

        [Category("Damage")]
        [Description("Circumstance bonus to damage for each point.")]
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
