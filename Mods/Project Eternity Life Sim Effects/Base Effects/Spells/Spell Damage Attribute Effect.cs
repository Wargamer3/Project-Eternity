using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds an attribute modifier of the spell user to the last damage added to the spell. Runs at the Spell Cast moment, after that damage is added.
    public sealed class SpellDamageAttributeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Attribute";

        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.STR;

        public SpellDamageAttributeEffect()
            : base(Name, false)
        {
        }

        public SpellDamageAttributeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Attribute);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.ListDamage.Count > 0)
            {
                SpellCastContext.ListDamage[SpellCastContext.ListDamage.Count - 1].Flat += SpellCastContext.LastingSpell.SpellUser.GetAttributeModifier(_Attribute);
            }

            return _Attribute.ToString();
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageAttributeEffect NewEffect = new SpellDamageAttributeEffect(Params);
            NewEffect._Attribute = _Attribute;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageAttributeEffect CopyEffect = (SpellDamageAttributeEffect)Copy;
            _Attribute = CopyEffect._Attribute;
        }

        #region Properties

        [Category("Damage")]
        [Description("The attribute whose modifier is added.")]
        [DefaultValue(PlayerCharacter.CharacterStats.STR)]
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
