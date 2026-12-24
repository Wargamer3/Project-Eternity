using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the creatures it affects resist damage types, or are weak to them, by an amount and an attribute modifier of the spell user, as a rage by its
    // Constitution. Runs at the Spell Cast moment.
    public sealed class SpellAttributeDefenseEffect : LifeSimEffect
    {
        public enum Defenses : byte { Resistance, Weakness }

        public const string Name = "Life Sim Spell Attribute Defense";

        private Defenses _Defense = Defenses.Resistance;
        private string _DamageTypes = "";
        private int _Amount = 3;
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.CON;

        public SpellAttributeDefenseEffect()
            : base(Name, false)
        {
        }

        public SpellAttributeDefenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Defense = (Defenses)BR.ReadByte();
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Defense);
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write((byte)_Attribute);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            int DefenseAmount = _Amount + LastingSpell.SpellUser.GetAttributeModifier(_Attribute);
            if (_Defense == Defenses.Resistance)
            {
                List<string> ListDamageType = new List<string>(_DamageTypes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
                LastingSpell.ListResistance.Add(new ActiveSpellResistance(ListDamageType, DefenseAmount));
                return "Resistance " + DefenseAmount + " to " + _DamageTypes;
            }

            RollCondition WeaknessCondition = new RollCondition();
            WeaknessCondition.Name = SpellCastContext.CastSpell.Name + " weakness";
            WeaknessCondition.Value = DefenseAmount;
            WeaknessCondition.WeaknessTypes = _DamageTypes;
            WeaknessCondition.When = "Always";
            WeaknessCondition.Clock = "Spell";
            WeaknessCondition.OriginSpell = LastingSpell;
            WeaknessCondition.SourceSpell = LastingSpell;
            LastingSpell.HoldsConditions = true;
            SpellCastContext.ListCondition.Add(WeaknessCondition);
            return "Weakness " + DefenseAmount + " to " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttributeDefenseEffect NewEffect = new SpellAttributeDefenseEffect(Params);
            NewEffect._Defense = _Defense;
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._Attribute = _Attribute;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttributeDefenseEffect CopyEffect = (SpellAttributeDefenseEffect)Copy;
            _Defense = CopyEffect._Defense;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _Attribute = CopyEffect._Attribute;
        }

        #region Properties

        [Category("Defense")]
        [Description("Whether the creatures resist the damage or are weak to it.")]
        [DefaultValue(Defenses.Resistance)]
        public Defenses Defense
        {
            get
            {
                return _Defense;
            }
            set
            {
                _Defense = value;
            }
        }

        [Category("Defense")]
        [Description("Damage types, separated by commas, such as Piercing, Slashing.")]
        [DefaultValue("")]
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

        [Category("Defense")]
        [Description("Amount the attribute modifier is added to.")]
        [DefaultValue(3)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [Category("Defense")]
        [Description("Attribute of the spell user whose modifier is added to the amount.")]
        [DefaultValue(PlayerCharacter.CharacterStats.CON)]
        public PlayerCharacter.CharacterStats Attribute
        {
            get
            {
                return _Attribute;
            }
            set
            {
                _Attribute = value;
            }
        }

        #endregion
    }
}
