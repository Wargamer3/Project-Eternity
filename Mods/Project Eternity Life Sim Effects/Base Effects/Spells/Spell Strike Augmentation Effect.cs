using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each Strike that delivers the spell gains a status bonus to its attack and extra dice of one of the damage types, chosen for each Strike. Added at the Spell Cast moment.
    public sealed class SpellStrikeAugmentationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Augmentation";

        private int _StatusBonus = 1;
        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private int _DiceCountPerHeighten = 0;
        private string _DamageTypes = "Force";

        public SpellStrikeAugmentationEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeAugmentationEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StatusBonus = BR.ReadInt32();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _DamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StatusBonus);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_DamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.StrikeStatusBonus = _StatusBonus;
            SpellCastContext.StrikeDiceCount = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.StrikeDiceFaces = _DiceFaces;
            SpellCastContext.ListStrikeDamageType.Clear();
            SpellCastContext.ListStrikeDamageType.AddRange(_DamageTypes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeAugmentationEffect NewEffect = new SpellStrikeAugmentationEffect(Params);
            NewEffect._StatusBonus = _StatusBonus;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._DamageTypes = _DamageTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeAugmentationEffect CopyEffect = (SpellStrikeAugmentationEffect)Copy;
            _StatusBonus = CopyEffect._StatusBonus;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _DamageTypes = CopyEffect._DamageTypes;
        }

        #region Properties

        [Category("Strike")]
        [Description("Status bonus to the attack roll of each Strike.")]
        [DefaultValue(1)]
        public int StatusBonus
        {
            get
            {
                return _StatusBonus;
            }
            set
            {
                _StatusBonus = value;
            }
        }

        [Category("Dice")]
        [Description("Extra dice of each Strike at the rank of the spell.")]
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
        [Description("Number of faces of each extra die.")]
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

        [Category("Heightening")]
        [Description("Extra dice added for each heightened entry the cast rank reaches, one every heighten interval of the spell above its rank.")]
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

        [Category("Strike")]
        [Description("Damage types of the extra dice, separated by commas. The character chooses one of them for each Strike.")]
        [DefaultValue("Force")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        #endregion
    }
}
