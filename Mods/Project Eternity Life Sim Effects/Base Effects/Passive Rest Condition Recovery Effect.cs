using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A night of rest lowers a condition of the character by more than usual.
    public sealed class PassiveRestConditionRecoveryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Rest Condition Recovery";

        private string _ConditionName = "Drained";
        private int _AddedValue = 1;

        public PassiveRestConditionRecoveryEffect()
            : base(Name, false)
        {
        }

        public PassiveRestConditionRecoveryEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _AddedValue = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_AddedValue);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.RaiseRestRecovery(_ConditionName, _AddedValue);
            return _ConditionName + " falls by " + _AddedValue + " more each night";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveRestConditionRecoveryEffect NewEffect = new PassiveRestConditionRecoveryEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._AddedValue = _AddedValue;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveRestConditionRecoveryEffect CopyEffect = (PassiveRestConditionRecoveryEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _AddedValue = CopyEffect._AddedValue;
        }

        #region Properties

        [Category("Rest")]
        [Description("Name of the condition, such as Drained.")]
        [DefaultValue("Drained")]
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

        [Category("Rest")]
        [Description("How much more the value of the condition falls each night.")]
        [DefaultValue(1)]
        public int AddedValue
        {
            get
            {
                return _AddedValue;
            }

            set
            {
                _AddedValue = value;
            }
        }

        #endregion
    }
}
