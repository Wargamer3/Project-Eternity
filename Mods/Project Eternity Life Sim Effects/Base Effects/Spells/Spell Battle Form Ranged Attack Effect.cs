using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A ranged attack of the battle form the spell gives, as a ray or a bow. It uses the attack modifier of the form. Added at the Spell Cast moment.
    public sealed class SpellBattleFormRangedAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form Ranged Attack";

        private string _AttackName = "Ray";
        private string _DamageDice = "2d6";
        private int _DamageBonus = 0;
        private string _DamageType = "Fire";
        private string _TechniqueName = WeaponTechnique.BareHandsName;
        private string _TraitPaths = "";
        private int _RangeFeet = 60;
        private bool _HasRangeIncrements = false;

        public SpellBattleFormRangedAttackEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormRangedAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackName = BR.ReadString();
            _DamageDice = BR.ReadString();
            _DamageBonus = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _TraitPaths = BR.ReadString();
            _RangeFeet = BR.ReadInt32();
            _HasRangeIncrements = BR.ReadBoolean();
            _TechniqueName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackName);
            BW.Write(_DamageDice);
            BW.Write(_DamageBonus);
            BW.Write(_DamageType);
            BW.Write(_TraitPaths);
            BW.Write(_RangeFeet);
            BW.Write(_HasRangeIncrements);
            BW.Write(_TechniqueName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.Form == null)
            {
                LastingSpell.Form = new BattleForm();
            }

            List<string> ListTraitPath = new List<string>(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            SpellUnarmedAttack RangedAttack = new SpellUnarmedAttack(_AttackName, _DamageDice, _DamageType, Weapon.WeaponGroups.Brawling, ListTraitPath, 0);
            RangedAttack.TechniqueName = _TechniqueName;
            RangedAttack.RangeFeet = _RangeFeet;
            RangedAttack.HasRangeIncrements = _HasRangeIncrements;
            RangedAttack.RangedDamageBonus = _DamageBonus;
            LastingSpell.Form.ListAttack.Add(RangedAttack);
            return _AttackName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellBattleFormRangedAttackEffect NewEffect = new SpellBattleFormRangedAttackEffect(Params);
            NewEffect._AttackName = _AttackName;
            NewEffect._DamageDice = _DamageDice;
            NewEffect._DamageBonus = _DamageBonus;
            NewEffect._DamageType = _DamageType;
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._HasRangeIncrements = _HasRangeIncrements;
            NewEffect._TechniqueName = _TechniqueName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBattleFormRangedAttackEffect CopyEffect = (SpellBattleFormRangedAttackEffect)Copy;
            _AttackName = CopyEffect._AttackName;
            _DamageDice = CopyEffect._DamageDice;
            _DamageBonus = CopyEffect._DamageBonus;
            _DamageType = CopyEffect._DamageType;
            _TraitPaths = CopyEffect._TraitPaths;
            _RangeFeet = CopyEffect._RangeFeet;
            _HasRangeIncrements = CopyEffect._HasRangeIncrements;
            _TechniqueName = CopyEffect._TechniqueName;
        }

        #region Properties

        [Category("Effects")]
        [Description("Name of the attack.")]
        [DefaultValue("Ray")]
        public string AttackName
        {
            get
            {
                return _AttackName;
            }

            set
            {
                _AttackName = value;
            }
        }

        [Category("Effects")]
        [Description("Damage dice of the attack, such as 2d6.")]
        [DefaultValue("2d6")]
        public string DamageDice
        {
            get
            {
                return _DamageDice;
            }

            set
            {
                _DamageDice = value;
            }
        }

        [Category("Effects")]
        [Description("The bonus of its damage, instead of that of the form.")]
        [DefaultValue(0)]
        public int DamageBonus
        {
            get
            {
                return _DamageBonus;
            }

            set
            {
                _DamageBonus = value;
            }
        }

        [Category("Effects")]
        [Description("Damage type of the attack.")]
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

        [Category("Effects")]
        [Description("Traits of the attack, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Effects")]
        [Description("How far it reaches, in feet.")]
        [DefaultValue(60)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Effects")]
        [Description("True when the range is a range increment, as that of a bow.")]
        [DefaultValue(false)]
        public bool HasRangeIncrements
        {
            get
            {
                return _HasRangeIncrements;
            }

            set
            {
                _HasRangeIncrements = value;
            }
        }

        [Category("Effects")]
        [DisplayName("Technique")]
        [Description("How the body strikes with it: a file of Weapon Techniques, such as Jaws, Claws or Slam. Brawling is a blow of the fist.")]
        [DefaultValue(WeaponTechnique.BareHandsName)]
        [TypeConverter(typeof(WeaponTechniqueNameConverter))]
        public string TechniqueName
        {
            get
            {
                return _TechniqueName;
            }
            set
            {
                _TechniqueName = value;
            }
        }

        #endregion
    }
}
