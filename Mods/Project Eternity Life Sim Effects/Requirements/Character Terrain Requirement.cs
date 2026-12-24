using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is in one kind of natural terrain.
    public sealed class CharacterTerrainRequirement : LifeSimRequirement
    {
        private NaturalSurroundings.Terrains _Terrain = NaturalSurroundings.Terrains.Forest;

        public CharacterTerrainRequirement()
            : this(null)
        {
        }

        public CharacterTerrainRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Terrain", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Terrain = (NaturalSurroundings.Terrains)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Terrain);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.WildSkills.Surroundings.IsIn(_Terrain);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterTerrainRequirement NewRequirement = new CharacterTerrainRequirement(Params);
            NewRequirement._Terrain = _Terrain;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterTerrainRequirement CopyRequirement = (CharacterTerrainRequirement)Copy;
            _Terrain = CopyRequirement._Terrain;
        }

        #region Properties

        [Category("Terrain")]
        [Description("The kind of terrain. A dungeon counts as underground.")]
        [DefaultValue(NaturalSurroundings.Terrains.Forest)]
        public NaturalSurroundings.Terrains Terrain
        {
            get
            {
                return _Terrain;
            }
            set
            {
                _Terrain = value;
            }
        }

        #endregion
    }
}
