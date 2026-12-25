using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike deals precision dice on top of its usual ones (Strike Precision Dice), of which only the best count. Runs at the Before Strike Damage moment.
    public sealed class StrikeAddedPrecisionDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Added Precision Dice";

        private int _DiceCount = 2;
        private int _DiceFaces = 6;
        private bool _NeedsPrecisionDice = false;

        public StrikeAddedPrecisionDiceEffect()
            : base(Name, false)
        {
        }

        public StrikeAddedPrecisionDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _NeedsPrecisionDice = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_NeedsPrecisionDice);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.ListAddedPrecisionDice.Add(new AddedPrecisionDice(_DiceCount, _DiceFaces, _NeedsPrecisionDice));
            return "Precision +" + _DiceCount + "d" + _DiceFaces;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeAddedPrecisionDiceEffect NewEffect = new StrikeAddedPrecisionDiceEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._NeedsPrecisionDice = _NeedsPrecisionDice;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeAddedPrecisionDiceEffect CopyEffect = (StrikeAddedPrecisionDiceEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _NeedsPrecisionDice = CopyEffect._NeedsPrecisionDice;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many dice.")]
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

        [Category("Damage")]
        [Description("How many faces they have.")]
        [DefaultValue(6)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        [Category("Damage")]
        [Description("Only for a Strike that already deals precision damage, as a sneak attack.")]
        [DefaultValue(false)]
        public bool NeedsPrecisionDice
        {
            get
            {
                return _NeedsPrecisionDice;
            }
            set
            {
                _NeedsPrecisionDice = value;
            }
        }

        #endregion
    }
}
