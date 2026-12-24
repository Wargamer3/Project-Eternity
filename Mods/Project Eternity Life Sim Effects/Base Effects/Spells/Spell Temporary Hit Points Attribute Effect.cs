using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds an attribute modifier of the spell user, or of its target, to the temporary Hit Points the spell already gives, as Constitution for a rage. Runs at the Spell
    // Cast moment, after the effect that gives them.
    public sealed class SpellTemporaryHitPointsAttributeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Temporary Hit Points Attribute";

        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.CON;
        private bool _UsesTargetAttribute = false;

        public SpellTemporaryHitPointsAttributeEffect()
            : base(Name, false)
        {
        }

        public SpellTemporaryHitPointsAttributeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _UsesTargetAttribute = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Attribute);
            BW.Write(_UsesTargetAttribute);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter AttributeOwner = SpellCastContext.LastingSpell.SpellUser;
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (_UsesTargetAttribute && SpellCastContext.Target != null)
            {
                AttributeOwner = SpellCastContext.Target;
            }

            int Modifier = AttributeOwner.GetAttributeModifier(_Attribute);
            SpellCastContext.TemporaryHitPoints += Modifier;
            SpellCastContext.LastingSpell.TemporaryHitPoints += Modifier;
            return Modifier + " more temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTemporaryHitPointsAttributeEffect NewEffect = new SpellTemporaryHitPointsAttributeEffect(Params);
            NewEffect._Attribute = _Attribute;
            NewEffect._UsesTargetAttribute = _UsesTargetAttribute;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTemporaryHitPointsAttributeEffect CopyEffect = (SpellTemporaryHitPointsAttributeEffect)Copy;
            _Attribute = CopyEffect._Attribute;
            _UsesTargetAttribute = CopyEffect._UsesTargetAttribute;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("The attribute whose modifier is added.")]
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

        [Category("Temporary Hit Points")]
        [Description("True to count the attribute of the creature the spell targets instead of the one of the spell user.")]
        [DefaultValue(false)]
        public bool UsesTargetAttribute
        {
            get
            {
                return _UsesTargetAttribute;
            }
            set
            {
                _UsesTargetAttribute = value;
            }
        }

        #endregion
    }
}
