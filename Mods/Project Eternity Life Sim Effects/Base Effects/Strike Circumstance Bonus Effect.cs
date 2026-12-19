using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeCircumstanceBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Circumstance Bonus";

        private int _Bonus = 1;

        public StrikeCircumstanceBonusEffect()
            : base(Name, false)
        {
        }

        public StrikeCircumstanceBonusEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.RaiseCircumstanceBonus(_Bonus);

            return "Circumstance bonus " + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCircumstanceBonusEffect NewEffect = new StrikeCircumstanceBonusEffect(Params);

            NewEffect._Bonus = _Bonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeCircumstanceBonusEffect CopyEffect = (StrikeCircumstanceBonusEffect)Copy;

            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Strike")]
        [Description("Circumstance bonus to the attack roll. Only the highest circumstance bonus applies.")]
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
