using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Take Cover anywhere in a kind of terrain, without anything to get behind.
    public sealed class PassiveTerrainCoverEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Terrain Cover";

        private NaturalSurroundings.Terrains _Terrain = NaturalSurroundings.Terrains.Forest;

        public PassiveTerrainCoverEffect()
            : base(Name, false)
        {
        }

        public PassiveTerrainCoverEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Terrain = (NaturalSurroundings.Terrains)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Terrain);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListCoverTerrain.Add(_Terrain);
            return "Takes cover in " + _Terrain;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTerrainCoverEffect NewEffect = new PassiveTerrainCoverEffect(Params);
            NewEffect._Terrain = _Terrain;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTerrainCoverEffect CopyEffect = (PassiveTerrainCoverEffect)Copy;
            _Terrain = CopyEffect._Terrain;
        }

        #region Properties

        [Category("Terrain")]
        [Description("The terrain.")]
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
