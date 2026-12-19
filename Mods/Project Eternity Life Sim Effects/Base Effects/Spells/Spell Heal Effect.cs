using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell restores Hit Points to its target, heightened with the rank it is cast at. Added at the Spell Cast moment.
    public sealed class SpellHealEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Heal";

        private int _DiceCount = 1;
        private int _DiceFaces = 8;
        private int _Flat = 0;
        private int _DiceCountPerHeighten = 0;
        private int _FlatPerHeighten = 0;

        public SpellHealEffect()
            : base(Name, false)
        {
        }

        public SpellHealEffect(LifeSimCharacterParams Params)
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
            DamageExpression SpellHealing = new DamageExpression();
            SpellHealing.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            SpellHealing.Faces = _DiceFaces;
            SpellHealing.Bonus = _Flat + _FlatPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.ListHealing.Add(SpellHealing);
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealEffect NewEffect = new SpellHealEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._FlatPerHeighten = _FlatPerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealEffect CopyEffect = (SpellHealEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _FlatPerHeighten = CopyEffect._FlatPerHeighten;
        }

        #region Properties

        [Category("Dice")]
        [Description("Number of dice at the rank of the spell.")]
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

        [Category("Dice")]
        [Description("Number of faces of each die.")]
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

        [Category("Dice")]
        [Description("Hit Points added to the dice at the rank of the spell.")]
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

        [Category("Heightening")]
        [Description("Dice added for each heightened entry the cast rank reaches, one every heighten interval of the spell above its rank.")]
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

        [Category("Heightening")]
        [Description("Hit Points added for each heightened entry the cast rank reaches.")]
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
