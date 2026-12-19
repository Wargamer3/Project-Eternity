using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell gives the creatures it affects a battle form with these statistics. A later one replaces them, such as a heightened rank. Added at the Spell Cast moment.
    public sealed class SpellBattleFormEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form";

        private int _ArmorClassBase = 16;
        private int _AttackModifier = 9;
        private int _DamageBonus = 1;
        private PlayerCharacter.CharacterStats _AttackAttribute = PlayerCharacter.CharacterStats.STR;
        private bool _DoublesDamageDice = false;
        private bool _SetsSize = false;
        private CharacterAncestry.CharacterSizes _Size = CharacterAncestry.CharacterSizes.Medium;
        private int _ReachFeet = 0;
        private string _SkillProficiency = "";
        private int _SkillModifier = 0;
        private bool _AllowsSpellcasting = false;
        private string _BlockedTraitPaths = "";
        private bool _SetsArmorClass = true;

        public SpellBattleFormEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ArmorClassBase = BR.ReadInt32();
            _AttackModifier = BR.ReadInt32();
            _DamageBonus = BR.ReadInt32();
            _AttackAttribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _DoublesDamageDice = BR.ReadBoolean();
            _SetsSize = BR.ReadBoolean();
            _Size = (CharacterAncestry.CharacterSizes)BR.ReadByte();
            _ReachFeet = BR.ReadInt32();
            _SkillProficiency = BR.ReadString();
            _SkillModifier = BR.ReadInt32();
            _AllowsSpellcasting = BR.ReadBoolean();
            _BlockedTraitPaths = BR.ReadString();
            _SetsArmorClass = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ArmorClassBase);
            BW.Write(_AttackModifier);
            BW.Write(_DamageBonus);
            BW.Write((byte)_AttackAttribute);
            BW.Write(_DoublesDamageDice);
            BW.Write(_SetsSize);
            BW.Write((byte)_Size);
            BW.Write(_ReachFeet);
            BW.Write(_SkillProficiency);
            BW.Write(_SkillModifier);
            BW.Write(_AllowsSpellcasting);
            BW.Write(_BlockedTraitPaths);
            BW.Write(_SetsArmorClass);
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

            BattleForm Form = LastingSpell.Form;
            Form.ArmorClassBase = _ArmorClassBase;
            Form.SetsArmorClass = _SetsArmorClass;
            Form.AttackModifier = _AttackModifier;
            Form.DamageBonus = _DamageBonus;
            Form.AttackAttribute = _AttackAttribute;
            Form.DoublesDamageDice = _DoublesDamageDice;
            Form.HasSize = _SetsSize;
            Form.Size = _Size;
            Form.ReachFeet = _ReachFeet;
            Form.SkillProficiency = _SkillProficiency;
            Form.SkillModifier = _SkillModifier;
            Form.AllowsSpellcasting = _AllowsSpellcasting;
            Form.ListBlockedTraitPath.Clear();
            Form.ListBlockedTraitPath.AddRange(_BlockedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Battle Form";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBattleFormEffect NewEffect = new SpellBattleFormEffect(Params);
            NewEffect._ArmorClassBase = _ArmorClassBase;
            NewEffect._AttackModifier = _AttackModifier;
            NewEffect._DamageBonus = _DamageBonus;
            NewEffect._AttackAttribute = _AttackAttribute;
            NewEffect._DoublesDamageDice = _DoublesDamageDice;
            NewEffect._SetsSize = _SetsSize;
            NewEffect._Size = _Size;
            NewEffect._ReachFeet = _ReachFeet;
            NewEffect._SkillProficiency = _SkillProficiency;
            NewEffect._SkillModifier = _SkillModifier;
            NewEffect._AllowsSpellcasting = _AllowsSpellcasting;
            NewEffect._BlockedTraitPaths = _BlockedTraitPaths;
            NewEffect._SetsArmorClass = _SetsArmorClass;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBattleFormEffect CopyEffect = (SpellBattleFormEffect)Copy;
            _ArmorClassBase = CopyEffect._ArmorClassBase;
            _AttackModifier = CopyEffect._AttackModifier;
            _DamageBonus = CopyEffect._DamageBonus;
            _AttackAttribute = CopyEffect._AttackAttribute;
            _DoublesDamageDice = CopyEffect._DoublesDamageDice;
            _SetsSize = CopyEffect._SetsSize;
            _Size = CopyEffect._Size;
            _ReachFeet = CopyEffect._ReachFeet;
            _SkillProficiency = CopyEffect._SkillProficiency;
            _SkillModifier = CopyEffect._SkillModifier;
            _AllowsSpellcasting = CopyEffect._AllowsSpellcasting;
            _BlockedTraitPaths = CopyEffect._BlockedTraitPaths;
            _SetsArmorClass = CopyEffect._SetsArmorClass;
        }

        #region Properties

        [Category("Battle Form")]
        [Description("AC of the form: this plus the creature's level.")]
        [DefaultValue(16)]
        public int ArmorClassBase
        {
            get
            {
                return _ArmorClassBase;
            }
            set
            {
                _ArmorClassBase = value;
            }
        }

        [Category("Battle Form")]
        [Description("Attack modifier of the form's attacks, unless the creature's own unarmed attack modifier of the attribute is higher.")]
        [DefaultValue(9)]
        public int AttackModifier
        {
            get
            {
                return _AttackModifier;
            }
            set
            {
                _AttackModifier = value;
            }
        }

        [Category("Battle Form")]
        [Description("Damage bonus of the form's attacks, instead of the creature's.")]
        [DefaultValue(1)]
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

        [Category("Battle Form")]
        [Description("Attribute of the form's attacks, such as STR or DEX.")]
        [DefaultValue(PlayerCharacter.CharacterStats.STR)]
        public PlayerCharacter.CharacterStats AttackAttribute
        {
            get
            {
                return _AttackAttribute;
            }
            set
            {
                _AttackAttribute = value;
            }
        }

        [Category("Battle Form")]
        [Description("The form's attacks roll twice their damage dice.")]
        [DefaultValue(false)]
        public bool DoublesDamageDice
        {
            get
            {
                return _DoublesDamageDice;
            }
            set
            {
                _DoublesDamageDice = value;
            }
        }

        [Category("Battle Form")]
        [Description("The form has its own size.")]
        [DefaultValue(false)]
        public bool SetsSize
        {
            get
            {
                return _SetsSize;
            }
            set
            {
                _SetsSize = value;
            }
        }

        [Category("Battle Form")]
        [Description("Size of the form when it sets one.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes Size
        {
            get
            {
                return _Size;
            }
            set
            {
                _Size = value;
            }
        }

        [Category("Battle Form")]
        [Description("Reach of the form's attacks when theirs is shorter. 0 keeps theirs.")]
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

        [Category("Battle Form")]
        [Description("Skill the form sets, such as Athletics. Empty for none.")]
        [DefaultValue("")]
        public string SkillProficiency
        {
            get
            {
                return _SkillProficiency;
            }
            set
            {
                _SkillProficiency = value;
            }
        }

        [Category("Battle Form")]
        [Description("Modifier of the skill, unless the creature's own is higher.")]
        [DefaultValue(0)]
        public int SkillModifier
        {
            get
            {
                return _SkillModifier;
            }
            set
            {
                _SkillModifier = value;
            }
        }

        [Category("Battle Form")]
        [Description("The creature can cast spells in the form.")]
        [DefaultValue(false)]
        public bool AllowsSpellcasting
        {
            get
            {
                return _AllowsSpellcasting;
            }
            set
            {
                _AllowsSpellcasting = value;
            }
        }

        [Category("Battle Form")]
        [Description("Traits of the capabilities the creature cannot use in the form, such as the Manipulate trait, separated by |.")]
        [DefaultValue("")]
        public string BlockedTraitPaths
        {
            get
            {
                return _BlockedTraitPaths;
            }
            set
            {
                _BlockedTraitPaths = value;
            }
        }

        [Category("Battle Form")]
        [Description("True when the form sets the creature's AC to ArmorClassBase + its level, as a battle form. False keeps its own AC, as a polymorph into a plant.")]
        [DefaultValue(true)]
        public bool SetsArmorClass
        {
            get
            {
                return _SetsArmorClass;
            }
            set
            {
                _SetsArmorClass = value;
            }
        }

        #endregion
    }
}
