using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character deals its opponent at the moment damage equal to one of its attribute modifiers, as the bruise a Shove leaves.
    public sealed class EncounterAttributeDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Encounter Attribute Damage";

        private string _DamageType = "Bludgeoning";
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.STR;

        public EncounterAttributeDamageEffect()
            : base(Name, false)
        {
        }

        public EncounterAttributeDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write((byte)_Attribute);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.GetAttributeModifier(_Attribute) > 0;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter HurtCreature = Params.BattleContext.Opponent;
            int Damage = Params.BattleContext.Self.GetAttributeModifier(_Attribute);
            LifeSimCombatOperations.ApplyDamage(HurtCreature, _DamageType, Damage);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(HurtCreature).AddText(" takes ").AddNumber(Damage).AddText(" " + _DamageType.ToLowerInvariant() + " damage."));
            return Damage + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            EncounterAttributeDamageEffect NewEffect = new EncounterAttributeDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._Attribute = _Attribute;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EncounterAttributeDamageEffect CopyEffect = (EncounterAttributeDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _Attribute = CopyEffect._Attribute;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the damage.")]
        [DefaultValue("Bludgeoning")]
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

        [Category("Damage")]
        [Description("The attribute of the character whose modifier is dealt.")]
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
