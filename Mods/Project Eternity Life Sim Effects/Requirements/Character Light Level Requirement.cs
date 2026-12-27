using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the light is so where the character stands, magical lights and darkness counted.
    public sealed class CharacterLightLevelRequirement : LifeSimRequirement
    {
        private EncounterLight.LightLevels _Light = EncounterLight.LightLevels.Darkness;

        public CharacterLightLevelRequirement()
            : this(null)
        {
        }

        public CharacterLightLevelRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Light Level", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            if (Self.Combat.CombatEncounter == null)
            {
                return EncounterLight.GetWorldLightLevel(Self) == _Light;
            }

            return EncounterLight.GetLightLevel(Self.Combat.CombatEncounter.Fight, Self) == _Light;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterLightLevelRequirement NewRequirement = new CharacterLightLevelRequirement(Params);
            NewRequirement._Light = _Light;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterLightLevelRequirement CopyRequirement = (CharacterLightLevelRequirement)Copy;
            _Light = CopyRequirement._Light;
        }

        #region Properties

        [Category("Light")]
        [Description("The light: Darkness, Dim or Bright.")]
        [DefaultValue(EncounterLight.LightLevels.Darkness)]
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
