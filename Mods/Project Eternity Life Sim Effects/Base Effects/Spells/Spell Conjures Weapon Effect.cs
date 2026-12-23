using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes a weapon for each creature the spell affects, as a sword of fire. It appears in the creature's hands when they are free, on the ground otherwise, and vanishes when the
    // spell ends. The skills of the spell that act on Strikes act on those made with it. Runs at the Spell Cast moment.
    public sealed class SpellConjuresWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Conjures Weapon";

        private string _WeaponPath = "";
        private string _DamageType = "Fire";
        private int _TouchDiceCount = 1;
        private int _TouchDiceFaces = 6;

        public SpellConjuresWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellConjuresWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponPath = BR.ReadString();
            _DamageType = BR.ReadString();
            _TouchDiceCount = BR.ReadInt32();
            _TouchDiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaponPath);
            BW.Write(_DamageType);
            BW.Write(_TouchDiceCount);
            BW.Write(_TouchDiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ConjuredWeapon = new SpellConjuredWeapon(_WeaponPath, _DamageType, _TouchDiceCount, _TouchDiceFaces);
            return "Conjures " + _WeaponPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellConjuresWeaponEffect NewEffect = new SpellConjuresWeaponEffect(Params);
            NewEffect._WeaponPath = _WeaponPath;
            NewEffect._DamageType = _DamageType;
            NewEffect._TouchDiceCount = _TouchDiceCount;
            NewEffect._TouchDiceFaces = _TouchDiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConjuresWeaponEffect CopyEffect = (SpellConjuresWeaponEffect)Copy;
            _WeaponPath = CopyEffect._WeaponPath;
            _DamageType = CopyEffect._DamageType;
            _TouchDiceCount = CopyEffect._TouchDiceCount;
            _TouchDiceFaces = CopyEffect._TouchDiceFaces;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Path of the weapon under Life Sim/Weapons, without the extension.")]
        [DefaultValue("")]
        public string WeaponPath
        {
            get
            {
                return _WeaponPath;
            }
            set
            {
                _WeaponPath = value;
            }
        }

        [Category("Weapon")]
        [Description("Damage type of the weapon.")]
        [DefaultValue("Fire")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Touch")]
        [Description("Dice of damage another creature takes when it touches the weapon, Strikes with it or tries to Disarm it. 0 for none.")]
        [DefaultValue(1)]
        public int TouchDiceCount
        {
            get
            {
                return _TouchDiceCount;
            }
            set
            {
                _TouchDiceCount = value;
            }
        }

        [Category("Touch")]
        [Description("Number of faces of each of those dice.")]
        [DefaultValue(6)]
        public int TouchDiceFaces
        {
            get
            {
                return _TouchDiceFaces;
            }
            set
            {
                _TouchDiceFaces = value;
            }
        }

        #endregion
    }
}
