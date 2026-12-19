using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Precision damage dice, such as Sneak Attack, added to a Strike that hits and doubled with the rest on a critical hit.
    // When several sources apply to the same Strike, the one with the most damage is kept.
    public sealed class StrikePrecisionDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Precision Dice";

        private int _DiceCount = 1;
        private int _DiceFaces = 6;

        public StrikePrecisionDiceEffect()
            : base(Name, false)
        {
        }

        public StrikePrecisionDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (_DiceCount * (_DiceFaces + 1) > Roll.PrecisionDiceCount * (Roll.PrecisionFaces + 1))
            {
                Roll.PrecisionDiceCount = _DiceCount;
                Roll.PrecisionFaces = _DiceFaces;
            }

            return "Precision " + _DiceCount + "d" + _DiceFaces;
        }

        protected override BaseEffect DoCopy()
        {
            StrikePrecisionDiceEffect NewEffect = new StrikePrecisionDiceEffect(Params);

            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikePrecisionDiceEffect CopyEffect = (StrikePrecisionDiceEffect)Copy;

            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Strike")]
        [Description("Number of precision damage dice added to the Strike.")]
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

        [Category("Strike")]
        [Description("Faces of each precision damage die.")]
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

        #endregion
    }
}
