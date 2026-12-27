using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the opponent stands in this light, as an enemy whose shadow is lost in the dark.
    public sealed class OpponentLightLevelRequirement : LifeSimRequirement
    {
        private EncounterLight.LightLevels _Light = EncounterLight.LightLevels.Darkness;

        public OpponentLightLevelRequirement()
            : this(null)
        {
        }

        public OpponentLightLevelRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Light Level", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return EncounterLight.GetLightLevel(Params.BattleContext.Fight, Opponent) == _Light;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentLightLevelRequirement NewRequirement = new OpponentLightLevelRequirement(Params);
            NewRequirement._Light = _Light;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentLightLevelRequirement CopyRequirement = (OpponentLightLevelRequirement)Copy;
            _Light = CopyRequirement._Light;
        }

        #region Properties

        [Category("Light")]
        [Description("The light the opponent must stand in.")]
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
