using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent of the character no longer has a condition the character gave it, as a weak point it has just struck.
    public sealed class OpponentLosesConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Opponent Loses Condition";

        private string _ConditionName = "";

        public OpponentLosesConditionEffect()
            : base(Name, false)
        {
        }

        public OpponentLosesConditionEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            ActiveCondition GivenCondition = Opponent.Combat.FindConditionFrom(_ConditionName, Params.BattleContext.Self);
            if (GivenCondition != null)
            {
                Opponent.Combat.EndCondition(GivenCondition);
            }

            return "Ends " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            OpponentLosesConditionEffect NewEffect = new OpponentLosesConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OpponentLosesConditionEffect CopyEffect = (OpponentLosesConditionEffect)Copy;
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
