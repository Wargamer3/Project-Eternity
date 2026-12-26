using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When some conditions of the character fall by themselves or are lowered, they fall by more, as the fear of a mind at peace.
    public sealed class PassiveConditionDecreaseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Condition Decrease";

        private string _ConditionNames = "Frightened";
        private int _Amount = 2;

        public PassiveConditionDecreaseEffect()
            : base(Name, false)
        {
        }

        public PassiveConditionDecreaseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionNames = BR.ReadString();
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionNames);
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (string ConditionName in _ConditionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.BattleContext.Self.Combat.RaiseConditionDecrease(ConditionName, _Amount);
            }

            return _ConditionNames + " falls by " + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveConditionDecreaseEffect NewEffect = new PassiveConditionDecreaseEffect(Params);
            NewEffect._ConditionNames = _ConditionNames;
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveConditionDecreaseEffect CopyEffect = (PassiveConditionDecreaseEffect)Copy;
            _ConditionNames = CopyEffect._ConditionNames;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Condition")]
        [Description("The conditions, separated by |, as Frightened|Stupefied.")]
        [DefaultValue("Frightened")]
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

        [Category("Condition")]
        [Description("How much their value falls at least each time.")]
        [DefaultValue(2)]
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

        #endregion
    }
}
