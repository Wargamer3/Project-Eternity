using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is in natural terrain, away from towns, buildings and dungeons.
    public sealed class CharacterInNaturalTerrainRequirement : LifeSimRequirement
    {
        private bool _InFavoredTerrain = false;

        public CharacterInNaturalTerrainRequirement()
            : this(null)
        {
        }

        public CharacterInNaturalTerrainRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character In Natural Terrain", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _InFavoredTerrain = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_InFavoredTerrain);
        }

        public override bool CanActivatePassive()
        {
            WildSkills Skills = Params.BattleContext.Self.Combat.WildSkills;
            if (_InFavoredTerrain)
            {
                return Skills.IsInFavoredTerrain();
            }

            return Skills.Surroundings.IsNatural();
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterInNaturalTerrainRequirement NewRequirement = new CharacterInNaturalTerrainRequirement(Params);
            NewRequirement._InFavoredTerrain = _InFavoredTerrain;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterInNaturalTerrainRequirement CopyRequirement = (CharacterInNaturalTerrainRequirement)Copy;
            _InFavoredTerrain = CopyRequirement._InFavoredTerrain;
        }

        #region Properties

        [Category("Terrain")]
        [Description("It is in a kind of terrain it favors, as Passive Terrain Benefit gives them.")]
        [DefaultValue(false)]
        public bool InFavoredTerrain
        {
            get
            {
                return _InFavoredTerrain;
            }
            set
            {
                _InFavoredTerrain = value;
            }
        }

        #endregion
    }
}
