using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The circumstance bonus of the raised shield of the character counts for its saving throws too.
    public sealed class PassiveRaisedShieldSaveBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Raised Shield Save Bonus";

        private string _SavingThrows = "Reflex";

        public PassiveRaisedShieldSaveBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveRaisedShieldSaveBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SavingThrows = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SavingThrows);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.RaisedShieldSavingThrows = _SavingThrows;
            return "Raised shield counts for " + _SavingThrows;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveRaisedShieldSaveBonusEffect NewEffect = new PassiveRaisedShieldSaveBonusEffect(Params);
            NewEffect._SavingThrows = _SavingThrows;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveRaisedShieldSaveBonusEffect CopyEffect = (PassiveRaisedShieldSaveBonusEffect)Copy;
            _SavingThrows = CopyEffect._SavingThrows;
        }

        #region Properties

        [Category("Shield")]
        [Description("The saving throws, separated by commas: Fortitude, Reflex, Will.")]
        [DefaultValue("Reflex")]
        public string SavingThrows
        {
            get
            {
                return _SavingThrows;
            }
            set
            {
                _SavingThrows = value;
            }
        }

        #endregion
    }
}
