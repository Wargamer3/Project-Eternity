using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many damage dice the weapon has, as a striking rune sets it: a weapon that has as many keeps its own. Runs at the Before Strike Roll moment.
    public sealed class StrikeWeaponDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Weapon Dice";

        private int _DiceCount = 2;

        public StrikeWeaponDiceEffect()
            : base(Name, false)
        {
        }

        public StrikeWeaponDiceEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.RaiseWeaponDice(_DiceCount);
            return _DiceCount + " weapon damage dice";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeWeaponDiceEffect NewEffect = new StrikeWeaponDiceEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeWeaponDiceEffect CopyEffect = (StrikeWeaponDiceEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
        }

        #region Properties

        [Category("Rune")]
        [Description("Weapon damage dice: 2 for striking, 3 for greater striking, 4 for major striking.")]
        [DefaultValue(2)]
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
