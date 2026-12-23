using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeDeadlyDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Deadly Dice";

        private int _DiceFaces = 8;
        private int _DiceCount = 1;

        public StrikeDeadlyDiceEffect()
            : base(Name, false)
        {
        }

        public StrikeDeadlyDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceFaces = BR.ReadInt32();
            _DiceCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceFaces);
            BW.Write(_DiceCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            int AddedDiceCount = _DiceCount;
            // A greater striking rune adds two dice and a major striking rune three. The dice of a printed attack already count them.
            if (Roll.Weapon != null && !Roll.Weapon.HasPrintedAttackBonus)
            {
                AddedDiceCount = Math.Max(AddedDiceCount, Roll.WeaponDiceCount - 1);
            }

            // Only the largest pool of extra dice is kept.
            if (AddedDiceCount * _DiceFaces > Roll.ExtraDiceCount * Roll.ExtraFaces)
            {
                Roll.ExtraDiceCount = AddedDiceCount;
                Roll.ExtraFaces = _DiceFaces;
            }

            return "Extra dice " + AddedDiceCount + "d" + _DiceFaces;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDeadlyDiceEffect NewEffect = new StrikeDeadlyDiceEffect(Params);

            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DiceCount = _DiceCount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeDeadlyDiceEffect CopyEffect = (StrikeDeadlyDiceEffect)Copy;

            _DiceFaces = CopyEffect._DiceFaces;
            _DiceCount = CopyEffect._DiceCount;
        }

        #region Properties

        [Category("Strike")]
        [Description("Faces of the dice added to the damage.")]
        [DefaultValue(8)]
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

        [Category("Strike")]
        [Description("Number of dice added to the damage. A greater or major striking rune on the weapon raises it.")]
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
