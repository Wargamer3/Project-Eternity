using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives each creature the spell affects Temporary Hit Points, which it loses when the spell ends.
    public sealed class SpellTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Temporary Hit Points";

        private int _DiceCount = 0;
        private int _DiceFaces = 0;
        private int _Flat = 0;
        private int _DiceCountPerHeighten = 0;
        private int _FlatPerHeighten = 0;

        public SpellTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellTemporaryHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _FlatPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_FlatPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int DiceCount = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            int Amount = _Flat + _FlatPerHeighten * SpellCastContext.HeightenSteps;
            for (int D = 0; D < DiceCount; D++)
            {
                Amount += RandomHelper.Next(_DiceFaces) + 1;
            }

            SpellCastContext.TemporaryHitPoints = Amount;
            // Temporary Hit Points do not add up: a higher amount given by the same spell, such as at a higher rank, replaces a lower one.
            SpellCastContext.LastingSpell.TemporaryHitPoints = Math.Max(SpellCastContext.LastingSpell.TemporaryHitPoints, Amount);
            return Amount + " temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTemporaryHitPointsEffect NewEffect = new SpellTemporaryHitPointsEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._FlatPerHeighten = _FlatPerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTemporaryHitPointsEffect CopyEffect = (SpellTemporaryHitPointsEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _FlatPerHeighten = CopyEffect._FlatPerHeighten;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("Number of dice rolled for the Temporary Hit Points.")]
        [DefaultValue(0)]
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

        [Category("Temporary Hit Points")]
        [Description("Faces of each die.")]
        [DefaultValue(0)]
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

        [Category("Temporary Hit Points")]
        [Description("Temporary Hit Points added to the dice.")]
        [DefaultValue(0)]
        public int Flat
        {
            get
            {
                return _Flat;
            }
            set
            {
                _Flat = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("Dice added for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int DiceCountPerHeighten
        {
            get
            {
                return _DiceCountPerHeighten;
            }
            set
            {
                _DiceCountPerHeighten = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("Temporary Hit Points added for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int FlatPerHeighten
        {
            get
            {
                return _FlatPerHeighten;
            }
            set
            {
                _FlatPerHeighten = value;
            }
        }

        #endregion
    }
}
