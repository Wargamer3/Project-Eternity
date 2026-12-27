using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the sky or the lamps of the world light the place of the character so.
    public sealed class CharacterWorldLightRequirement : LifeSimRequirement
    {
        private EncounterLight.LightLevels _Light = EncounterLight.LightLevels.Bright;

        public CharacterWorldLightRequirement()
            : this(null)
        {
        }

        public CharacterWorldLightRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character World Light", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Light = (EncounterLight.LightLevels)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Light);
        }

        public override bool CanActivatePassive()
        {
            return EncounterLight.GetWorldLightLevel(Params.BattleContext.Self) == _Light;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWorldLightRequirement NewRequirement = new CharacterWorldLightRequirement(Params);
            NewRequirement._Light = _Light;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWorldLightRequirement CopyRequirement = (CharacterWorldLightRequirement)Copy;
            _Light = CopyRequirement._Light;
        }

        #region Properties

        [Category("Light")]
        [Description("The light: Darkness, Dim or Bright.")]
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
