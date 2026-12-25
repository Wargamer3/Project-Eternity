using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character no longer has a condition, as a fury it has just spent.
    public sealed class EndsOwnConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Ends Own Condition";

        private string _ConditionName = "";

        public EndsOwnConditionEffect()
            : base(Name, false)
        {
        }

        public EndsOwnConditionEffect(LifeSimCharacterParams Params)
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
            CharacterCombat OwnCombat = Params.BattleContext.Self.Combat;
            ActiveCondition EndedCondition = OwnCombat.FindCondition(_ConditionName);
            if (EndedCondition != null)
            {
                OwnCombat.EndCondition(EndedCondition);
            }

            return "Ends " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            EndsOwnConditionEffect NewEffect = new EndsOwnConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EndsOwnConditionEffect CopyEffect = (EndsOwnConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Condition")]
        [Description("The name of the condition.")]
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

        #endregion
    }
}
