using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Creatures that suffer from a condition are off-guard to the character, as those it frightened. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveConditionLeavesOpeningEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Condition Leaves Opening";

        private string _ConditionName = "Frightened";

        public PassiveConditionLeavesOpeningEffect()
            : base(Name, false)
        {
        }

        public PassiveConditionLeavesOpeningEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListOpeningConditionName.Add(_ConditionName);
            return _ConditionName + " leaves an opening";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveConditionLeavesOpeningEffect NewEffect = new PassiveConditionLeavesOpeningEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveConditionLeavesOpeningEffect CopyEffect = (PassiveConditionLeavesOpeningEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Opening")]
        [Description("The name of the condition.")]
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

        #endregion
    }
}
