using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a bonus to its skill checks against a creature that is off-guard to it. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveOffGuardCheckBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Off-Guard Check Bonus";

        private int _Bonus = 1;

        public PassiveOffGuardCheckBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveOffGuardCheckBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.OffGuardCheckBonus += _Bonus;
            return "Checks against off-guard creatures +" + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveOffGuardCheckBonusEffect NewEffect = new PassiveOffGuardCheckBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveOffGuardCheckBonusEffect CopyEffect = (PassiveOffGuardCheckBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Bonus")]
        [Description("The bonus to the check.")]
        [DefaultValue(1)]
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
