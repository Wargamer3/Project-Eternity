using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a status bonus to a saving throw of the character.
    public sealed class PassiveSaveStatusBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Save Status Bonus";

        private string _SavingThrow = "";
        private int _Bonus;

        public PassiveSaveStatusBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveSaveStatusBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SavingThrow = BR.ReadString();
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SavingThrow);
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return !string.IsNullOrWhiteSpace(_SavingThrow) && _Bonus > 0;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.RaiseSaveStatusBonus(_SavingThrow, _Bonus);

            return _SavingThrow + " status bonus +" + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSaveStatusBonusEffect NewEffect = new PassiveSaveStatusBonusEffect(Params);

            NewEffect._SavingThrow = _SavingThrow;
            NewEffect._Bonus = _Bonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSaveStatusBonusEffect CopyEffect = (PassiveSaveStatusBonusEffect)Copy;

            _SavingThrow = CopyEffect._SavingThrow;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Saving Throw")]
        [Description("Saving throw that receives the status bonus, such as Fortitude, Reflex, or Will.")]
        [DefaultValue("")]
        public string SavingThrow
        {
            get
            {
                return _SavingThrow;
            }

            set
            {
                _SavingThrow = value;
            }
        }

        [Category("Saving Throw")]
        [Description("Status bonus applied to the saving throw roll.")]
        [DefaultValue(0)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
