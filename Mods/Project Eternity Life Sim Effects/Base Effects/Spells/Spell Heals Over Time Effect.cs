using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects regain Hit Points as time goes by outside a fight, as every ten minutes. Added at the Spell Cast moment.
    public sealed class SpellHealsOverTimeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Heals Over Time";

        private int _Minutes = 10;
        private int _DiceCount = 2;
        private int _DiceFaces = 4;
        private int _DiceCountPerHeighten = 0;

        public SpellHealsOverTimeEffect()
            : base(Name, false)
        {
        }

        public SpellHealsOverTimeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Minutes = BR.ReadInt32();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Minutes);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DiceCountPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.LastingSpell.TimeHealing = new SpellTimeHealing(_Minutes, _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps, _DiceFaces);
            return "Heals every " + _Minutes + " minutes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealsOverTimeEffect NewEffect = new SpellHealsOverTimeEffect(Params);
            NewEffect._Minutes = _Minutes;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealsOverTimeEffect CopyEffect = (SpellHealsOverTimeEffect)Copy;
            _Minutes = CopyEffect._Minutes;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
        }

        #region Properties

        [Category("Effects")]
        [Description("How many minutes go by between two healings.")]
        [DefaultValue(10)]
        public int Minutes
        {
            get
            {
                return _Minutes;
            }

            set
            {
                _Minutes = value;
            }
        }

        [Category("Effects")]
        [Description("The dice of each healing.")]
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

        [Category("Effects")]
        [Description("The faces of each die.")]
        [DefaultValue(4)]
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

        [Category("Effects")]
        [Description("The dice added for each heightening of the spell.")]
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

        #endregion
    }
}
