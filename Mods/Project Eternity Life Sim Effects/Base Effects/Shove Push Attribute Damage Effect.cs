using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When an object stops a creature the character pushes, the creature takes damage equal to an attribute modifier of the character, 1 at least. Runs at the After Shove
    // Push moment.
    public sealed class ShovePushAttributeDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shove Push Attribute Damage";

        private string _DamageType = "Bludgeoning";
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.STR;

        public ShovePushAttributeDamageEffect()
            : base(Name, false)
        {
        }

        public ShovePushAttributeDamageEffect(LifeSimCharacterParams Params)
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
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CombatPushResult PushResult = Params.ShovePushContext.PushResult;
            if (!PushResult.HitSolid)
            {
                return "No collision";
            }

            int Damage = Math.Max(1, Params.BattleContext.Self.GetAttributeModifier(_Attribute));
            LifeSimCombatOperations.ApplyDamage(PushResult.Target, _DamageType, Damage);
            CombatLogLine CollisionLine = new CombatLogLine().AddCombatant(PushResult.Target).AddText(" hits a solid obstacle for ").AddNumber(Damage).AddText(" damage.");
            Params.BattleContext.Fight.ReportOutcome(CollisionLine);
            return Damage + " collision damage";
        }

        protected override BaseEffect DoCopy()
        {
            ShovePushAttributeDamageEffect NewEffect = new ShovePushAttributeDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._Attribute = _Attribute;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShovePushAttributeDamageEffect CopyEffect = (ShovePushAttributeDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _Attribute = CopyEffect._Attribute;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the damage of the collision.")]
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
        [Description("The attribute of the character whose modifier is the damage.")]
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
