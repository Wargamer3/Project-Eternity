using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack roll of the spell uses the proficiency of its user with a category of weapons and its Strength, instead of its spell attack modifier, as a spirit that fights
    // as well as its user. Runs at the Spell Cast moment.
    public sealed class SpellWeaponAttackBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weapon Attack Bonus";

        private Weapon.WeaponCategories _WeaponCategory = Weapon.WeaponCategories.Martial;
        private int _ItemBonus = 0;

        public SpellWeaponAttackBonusEffect()
            : base(Name, false)
        {
        }

        public SpellWeaponAttackBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponCategory = (Weapon.WeaponCategories)BR.ReadByte();
            _ItemBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_WeaponCategory);
            BW.Write(_ItemBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            Weapon CategoryWeapon = new Weapon();
            CategoryWeapon.WeaponCategory = _WeaponCategory;
            CategoryWeapon.WeaponType = Weapon.WeaponTypes.Melee;
            SpellCastContext.AttackBonus = PracticeMath.AttackBonus(SpellCastContext.LastingSpell.SpellUser, CategoryWeapon) + _ItemBonus;
            return "Attack " + SpellCastContext.AttackBonus;
        }

        protected override BaseEffect DoCopy()
        {
            SpellWeaponAttackBonusEffect NewEffect = new SpellWeaponAttackBonusEffect(Params);
            NewEffect._WeaponCategory = _WeaponCategory;
            NewEffect._ItemBonus = _ItemBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWeaponAttackBonusEffect CopyEffect = (SpellWeaponAttackBonusEffect)Copy;
            _WeaponCategory = CopyEffect._WeaponCategory;
            _ItemBonus = CopyEffect._ItemBonus;
        }

        #region Properties

        [Category("Attack")]
        [Description("The category of weapons whose proficiency counts.")]
        [DefaultValue(Weapon.WeaponCategories.Martial)]
        public Weapon.WeaponCategories WeaponCategory
        {
            get
            {
                return _WeaponCategory;
            }
            set
            {
                _WeaponCategory = value;
            }
        }

        [Category("Attack")]
        [Description("The item bonus of the attack.")]
        [DefaultValue(0)]
        public int ItemBonus
        {
            get
            {
                return _ItemBonus;
            }
            set
            {
                _ItemBonus = value;
            }
        }

        #endregion
    }
}
