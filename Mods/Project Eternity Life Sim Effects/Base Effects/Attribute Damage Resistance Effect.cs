using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the damage threatens, the character or another one, resists it by the character's attribute modifier, as in a field of energy its wisdom keeps up. Runs at
    // the Would Take Damage moment.
    public sealed class AttributeDamageResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Attribute Damage Resistance";

        private string _DamageTypes = "All";
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.WIS;

        public AttributeDamageResistanceEffect()
            : base(Name, false)
        {
        }

        public AttributeDamageResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write((byte)_Attribute);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Protector = Params.BattleContext.Self;
            int Resistance = Protector.GetAttributeModifier(_Attribute);
            Params.DamageContext.Reactions.ListProtection.Add(new DamageProtection(Params.BattleContext.ThreatenedCreature, _DamageTypes, Resistance));
            return "Resistance " + Resistance + " to " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            AttributeDamageResistanceEffect NewEffect = new AttributeDamageResistanceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Attribute = _Attribute;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AttributeDamageResistanceEffect CopyEffect = (AttributeDamageResistanceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Attribute = CopyEffect._Attribute;
        }

        #region Properties

        [Category("Resistance")]
        [Description("The damage types, separated by |, or All.")]
        [DefaultValue("All")]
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

        [Category("Resistance")]
        [Description("The attribute of the character whose modifier is resisted.")]
        [DefaultValue(PlayerCharacter.CharacterStats.WIS)]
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
