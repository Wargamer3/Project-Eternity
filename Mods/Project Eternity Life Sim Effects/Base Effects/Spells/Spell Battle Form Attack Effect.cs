using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's battle form gets an unarmed attack, such as a bear's jaws. Added at the Spell Cast moment, usually for one of the spell's choices.
    public sealed class SpellBattleFormAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form Attack";

        private string _AttackName = "Jaws";
        private string _DamageDice = "2d8";
        private string _DamageType = "Piercing";
        private string _TechniqueName = WeaponTechnique.BareHandsName;
        private string _TraitPaths = "";
        private int _ReachFeet = 0;

        public SpellBattleFormAttackEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackName = BR.ReadString();
            _DamageDice = BR.ReadString();
            _DamageType = BR.ReadString();
            _TraitPaths = BR.ReadString();
            _ReachFeet = BR.ReadInt32();
            _TechniqueName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackName);
            BW.Write(_DamageDice);
            BW.Write(_DamageType);
            BW.Write(_TraitPaths);
            BW.Write(_ReachFeet);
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
            SpellUnarmedAttack FormAttack = new SpellUnarmedAttack(_AttackName, _DamageDice, _DamageType, Weapon.WeaponGroups.Brawling, ListTraitPath, _ReachFeet);
            FormAttack.TechniqueName = _TechniqueName;
            LastingSpell.Form.ListAttack.Add(FormAttack);
            return _AttackName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellBattleFormAttackEffect NewEffect = new SpellBattleFormAttackEffect(Params);
            NewEffect._AttackName = _AttackName;
            NewEffect._DamageDice = _DamageDice;
            NewEffect._DamageType = _DamageType;
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._ReachFeet = _ReachFeet;
            NewEffect._TechniqueName = _TechniqueName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBattleFormAttackEffect CopyEffect = (SpellBattleFormAttackEffect)Copy;
            _AttackName = CopyEffect._AttackName;
            _DamageDice = CopyEffect._DamageDice;
            _DamageType = CopyEffect._DamageType;
            _TraitPaths = CopyEffect._TraitPaths;
            _ReachFeet = CopyEffect._ReachFeet;
            _TechniqueName = CopyEffect._TechniqueName;
        }

        #region Properties

        [Category("Battle Form Attack")]
        [Description("Name of the attack.")]
        [DefaultValue("Jaws")]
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

        [Category("Battle Form Attack")]
        [Description("Damage dice of the attack, such as 2d8. The form adds its damage bonus.")]
        [DefaultValue("2d8")]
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

        [Category("Battle Form Attack")]
        [Description("Damage type of the attack.")]
        [DefaultValue("Piercing")]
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

        [Category("Battle Form Attack")]
        [Description("Traits of the attack, such as the Agile trait, separated by |.")]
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

        [Category("Battle Form Attack")]
        [Description("Reach of the attack. 0 for 5 feet or the form's reach.")]
        [DefaultValue(0)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }
            set
            {
                _ReachFeet = value;
            }
        }

        [Category("Battle Form Attack")]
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
