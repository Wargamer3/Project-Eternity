using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell restores Hit Points for each level of its user, with one of its attribute modifiers, whatever the rank. Added at the Spell Cast moment.
    public sealed class SpellHealPerLevelEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Heal Per Level";

        private int _HitPointsPerLevel = 1;
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.Free;

        public SpellHealPerLevelEffect()
            : base(Name, false)
        {
        }

        public SpellHealPerLevelEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPointsPerLevel = BR.ReadInt32();
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPointsPerLevel);
            BW.Write((byte)_Attribute);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter SpellUser = Params.SpellCastContext.LastingSpell.SpellUser;
            DamageExpression SpellHealing = new DamageExpression();
            SpellHealing.Bonus = Math.Max(0, _HitPointsPerLevel * SpellUser.Level + SpellUser.GetAttributeModifier(_Attribute));
            Params.SpellCastContext.ListHealing.Add(SpellHealing);
            return "Heals " + SpellHealing.Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealPerLevelEffect NewEffect = new SpellHealPerLevelEffect(Params);
            NewEffect._HitPointsPerLevel = _HitPointsPerLevel;
            NewEffect._Attribute = _Attribute;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealPerLevelEffect CopyEffect = (SpellHealPerLevelEffect)Copy;
            _HitPointsPerLevel = CopyEffect._HitPointsPerLevel;
            _Attribute = CopyEffect._Attribute;
        }

        #region Properties

        [Category("Healing")]
        [Description("Hit Points for each level of the spell user.")]
        [DefaultValue(1)]
        public int HitPointsPerLevel
        {
            get
            {
                return _HitPointsPerLevel;
            }
            set
            {
                _HitPointsPerLevel = value;
            }
        }

        [Category("Healing")]
        [Description("The attribute modifier of the spell user added to them. Free for none.")]
        [DefaultValue(PlayerCharacter.CharacterStats.Free)]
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
