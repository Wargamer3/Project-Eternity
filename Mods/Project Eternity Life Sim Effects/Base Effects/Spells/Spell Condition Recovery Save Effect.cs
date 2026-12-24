using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the spell acts on attempts at once the save to recover from a condition, as if it had spent an action to, and each degree lowers the condition by its own
    // amount. Runs at any moment of the spell.
    public sealed class SpellConditionRecoverySaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition Recovery Save";

        private string _ConditionName = "";
        private int _CriticalSuccessAmount = 2;
        private int _SuccessAmount = 1;
        private int _FailureAmount = 0;

        public SpellConditionRecoverySaveEffect()
            : base(Name, false)
        {
        }

        public SpellConditionRecoverySaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _CriticalSuccessAmount = BR.ReadInt32();
            _SuccessAmount = BR.ReadInt32();
            _FailureAmount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_CriticalSuccessAmount);
            BW.Write(_SuccessAmount);
            BW.Write(_FailureAmount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.TimedOutcome.ListConditionRecovery.Add(new SpellConditionRecovery(_ConditionName, _CriticalSuccessAmount, _SuccessAmount, _FailureAmount));
            return "Save to recover from " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionRecoverySaveEffect NewEffect = new SpellConditionRecoverySaveEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._CriticalSuccessAmount = _CriticalSuccessAmount;
            NewEffect._SuccessAmount = _SuccessAmount;
            NewEffect._FailureAmount = _FailureAmount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionRecoverySaveEffect CopyEffect = (SpellConditionRecoverySaveEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _CriticalSuccessAmount = CopyEffect._CriticalSuccessAmount;
            _SuccessAmount = CopyEffect._SuccessAmount;
            _FailureAmount = CopyEffect._FailureAmount;
        }

        #region Properties

        [Category("Condition")]
        [Description("The condition it recovers from, as Sickened. Nothing happens without it, or when its content gives no save to recover.")]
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

        [Category("Degrees")]
        [Description("How much a critical success lowers the condition.")]
        [DefaultValue(2)]
        public int CriticalSuccessAmount
        {
            get
            {
                return _CriticalSuccessAmount;
            }
            set
            {
                _CriticalSuccessAmount = value;
            }
        }

        [Category("Degrees")]
        [Description("How much a success lowers the condition.")]
        [DefaultValue(1)]
        public int SuccessAmount
        {
            get
            {
                return _SuccessAmount;
            }
            set
            {
                _SuccessAmount = value;
            }
        }

        [Category("Degrees")]
        [Description("How much a failure lowers the condition. A critical failure never does.")]
        [DefaultValue(0)]
        public int FailureAmount
        {
            get
            {
                return _FailureAmount;
            }
            set
            {
                _FailureAmount = value;
            }
        }

        #endregion
    }
}
