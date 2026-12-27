using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell restores Hit Points equal to an attribute modifier of its user times part of its level, as a rest that heals. Added at the Spell Cast moment.
    public sealed class SpellHealsAttributeLevelsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Heals Attribute Levels";

        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.CON;
        private int _LevelsPerMultiple = 2;

        public SpellHealsAttributeLevelsEffect()
            : base(Name, false)
        {
        }

        public SpellHealsAttributeLevelsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _LevelsPerMultiple = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Attribute);
            BW.Write(_LevelsPerMultiple);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter SpellUser = Params.SpellCastContext.LastingSpell.SpellUser;
            DamageExpression SpellHealing = new DamageExpression();
            SpellHealing.Bonus = Math.Max(0, SpellUser.GetAttributeModifier(_Attribute) * (SpellUser.Level / _LevelsPerMultiple));
            Params.SpellCastContext.ListHealing.Add(SpellHealing);
            return "Heals " + SpellHealing.Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealsAttributeLevelsEffect NewEffect = new SpellHealsAttributeLevelsEffect(Params);
            NewEffect._Attribute = _Attribute;
            NewEffect._LevelsPerMultiple = _LevelsPerMultiple;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealsAttributeLevelsEffect CopyEffect = (SpellHealsAttributeLevelsEffect)Copy;
            _Attribute = CopyEffect._Attribute;
            _LevelsPerMultiple = CopyEffect._LevelsPerMultiple;
        }

        #region Properties

        [Category("Healing")]
        [Description("The attribute.")]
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

        [Category("Healing")]
        [Description("How many levels count once: 2 for half its level.")]
        [DefaultValue(2)]
        public int LevelsPerMultiple
        {
            get
            {
                return _LevelsPerMultiple;
            }

            set
            {
                _LevelsPerMultiple = value;
            }
        }

        #endregion
    }
}
