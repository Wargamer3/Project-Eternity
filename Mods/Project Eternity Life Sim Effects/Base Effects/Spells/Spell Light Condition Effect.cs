using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects have a condition while they stand where the light is strong enough, as a body of shadow that fades in the sun. They can't get rid of
    // it as long as they stay there. Added at the Spell Cast moment.
    public sealed class SpellLightConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Light Condition";

        private string _ConditionName = "Dazzled";
        private int _Value = 1;
        private EncounterLight.LightLevels _Light = EncounterLight.LightLevels.Bright;

        public SpellLightConditionEffect()
            : base(Name, false)
        {
        }

        public SpellLightConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
            _Light = (EncounterLight.LightLevels)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Value);
            BW.Write((byte)_Light);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListLightCondition.Add(new LightCondition(_ConditionName, _Value, _Light));
            return _ConditionName + " in the light";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLightConditionEffect NewEffect = new SpellLightConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            NewEffect._Light = _Light;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLightConditionEffect CopyEffect = (SpellLightConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
            _Light = CopyEffect._Light;
        }

        #region Properties

        [Category("Condition")]
        [Description("The name of the condition.")]
        [DefaultValue("Dazzled")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        [Category("Condition")]
        [Description("Its value.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }

            set
            {
                _Value = value;
            }
        }

        [Category("Condition")]
        [Description("The weakest light in which they have it.")]
        [DefaultValue(EncounterLight.LightLevels.Bright)]
        public EncounterLight.LightLevels Light
        {
            get
            {
                return _Light;
            }

            set
            {
                _Light = value;
            }
        }

        #endregion
    }
}
