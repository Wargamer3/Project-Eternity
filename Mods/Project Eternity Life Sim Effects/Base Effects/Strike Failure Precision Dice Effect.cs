using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike still deals precision damage when it fails without a critical failure, as half the damage of a finishing blow. The highest of these effects counts. A
    // creature immune to precision damage takes none. Runs at the Before Strike Roll moment.
    public sealed class StrikeFailurePrecisionDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Failure Precision Dice";

        private int _DiceCount = 2;
        private int _DiceFaces = 6;
        private int _Divisor = 2;

        public StrikeFailurePrecisionDiceEffect()
            : base(Name, false)
        {
        }

        public StrikeFailurePrecisionDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Divisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Divisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.RaiseFailurePrecision(new FailurePrecisionDice(_DiceCount, _DiceFaces, _Divisor));
            return "Deals precision damage on a failure";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeFailurePrecisionDiceEffect NewEffect = new StrikeFailurePrecisionDiceEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Divisor = _Divisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeFailurePrecisionDiceEffect CopyEffect = (StrikeFailurePrecisionDiceEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Divisor = CopyEffect._Divisor;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many dice are rolled.")]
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
        [Description("The faces of each die.")]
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
        [Description("What the total is divided by, rounded down, as 2 for half of it.")]
        [DefaultValue(2)]
        public int Divisor
        {
            get
            {
                return _Divisor;
            }

            set
            {
                _Divisor = value;
            }
        }

        #endregion
    }
}
