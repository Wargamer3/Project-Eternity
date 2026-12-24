using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lowers the value of a condition each time the character gains it, as courage lessens fear. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveConditionReliefEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Condition Relief";

        private string _ConditionName = "Frightened";
        private int _Amount = 1;

        public PassiveConditionReliefEffect()
            : base(Name, false)
        {
        }

        public PassiveConditionReliefEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.RaiseConditionRelief(_ConditionName, _Amount);

            return _ConditionName + " lowered by " + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveConditionReliefEffect NewEffect = new PassiveConditionReliefEffect(Params);

            NewEffect._ConditionName = _ConditionName;
            NewEffect._Amount = _Amount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveConditionReliefEffect CopyEffect = (PassiveConditionReliefEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Condition")]
        [Description("Name of the condition, such as Frightened.")]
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

        [Category("Condition")]
        [Description("How much lower its value is when the character gains it. At 0, the character does not gain it.")]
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
