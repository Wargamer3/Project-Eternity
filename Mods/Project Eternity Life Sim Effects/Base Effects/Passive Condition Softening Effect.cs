using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The penalties of a condition and the Hit Points it takes are those of a lower value. The value itself doesn't change.
    public sealed class PassiveConditionSofteningEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Condition Softening";

        private string _ConditionName = "Drained";
        private int _Amount = 1;

        public PassiveConditionSofteningEffect()
            : base(Name, false)
        {
        }

        public PassiveConditionSofteningEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.RaiseConditionSoftening(_ConditionName, _Amount);
            return _ConditionName + " counts as " + _Amount + " lower";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveConditionSofteningEffect NewEffect = new PassiveConditionSofteningEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveConditionSofteningEffect CopyEffect = (PassiveConditionSofteningEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Condition")]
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

        [Category("Condition")]
        [Description("How much lower the value it counts as is.")]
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

        #endregion
    }
}
