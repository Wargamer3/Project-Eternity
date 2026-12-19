using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeExtraDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Extra Damage";

        private int _Amount = 1;

        public StrikeExtraDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeExtraDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.ExtraDamage += _Amount;

            return "Extra damage " + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeExtraDamageEffect NewEffect = new StrikeExtraDamageEffect(Params);

            NewEffect._Amount = _Amount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeExtraDamageEffect CopyEffect = (StrikeExtraDamageEffect)Copy;

            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Strike")]
        [Description("Damage added to the strike.")]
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
