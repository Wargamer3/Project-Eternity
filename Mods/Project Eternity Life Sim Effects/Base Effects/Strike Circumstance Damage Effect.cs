using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A circumstance bonus to the damage of the Strike. Only the highest one applies. Runs at the Before Strike Damage moment.
    public sealed class StrikeCircumstanceDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Circumstance Damage";

        private int _Bonus = 0;

        public StrikeCircumstanceDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeCircumstanceDamageEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.RaiseCircumstanceDamageBonus(_Bonus);
            return "+" + _Bonus + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCircumstanceDamageEffect NewEffect = new StrikeCircumstanceDamageEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeCircumstanceDamageEffect CopyEffect = (StrikeCircumstanceDamageEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Strike")]
        [Description("Circumstance bonus to the damage.")]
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
