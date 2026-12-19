using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds weapon damage dice to the Strike.
    public sealed class StrikeExtraWeaponDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Extra Weapon Dice";

        private int _DiceCount = 1;

        public StrikeExtraWeaponDiceEffect()
            : base(Name, false)
        {
        }

        public StrikeExtraWeaponDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.DiceCount += _DiceCount;

            return "Extra weapon dice " + _DiceCount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeExtraWeaponDiceEffect NewEffect = new StrikeExtraWeaponDiceEffect(Params);

            NewEffect._DiceCount = _DiceCount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeExtraWeaponDiceEffect CopyEffect = (StrikeExtraWeaponDiceEffect)Copy;

            _DiceCount = CopyEffect._DiceCount;
        }

        #region Properties

        [Category("Damage")]
        [Description("Weapon damage dice added to the Strike.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        #endregion
    }
}
