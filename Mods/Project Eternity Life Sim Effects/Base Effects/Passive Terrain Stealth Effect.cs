using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the character does with its stealth in one kind of terrain, wherever a move takes it: hide in plain sight, or Sneak a short way without a check.
    public sealed class PassiveTerrainStealthEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Terrain Stealth";

        private NaturalSurroundings.Terrains _Terrain = NaturalSurroundings.Terrains.Forest;
        private bool _HidesWithoutCover = false;
        private int _UncheckedSneakFeet = 0;
        private int _FoeDistanceFeet = 10;

        public PassiveTerrainStealthEffect()
            : base(Name, false)
        {
        }

        public PassiveTerrainStealthEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Terrain = (NaturalSurroundings.Terrains)BR.ReadByte();
            _HidesWithoutCover = BR.ReadBoolean();
            _UncheckedSneakFeet = BR.ReadInt32();
            _FoeDistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Terrain);
            BW.Write(_HidesWithoutCover);
            BW.Write(_UncheckedSneakFeet);
            BW.Write(_FoeDistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.WildSkills.AddTerrainStealth(new TerrainStealth(_Terrain, _HidesWithoutCover, _UncheckedSneakFeet, _FoeDistanceFeet));
            return "Knows the terrain: " + _Terrain;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTerrainStealthEffect NewEffect = new PassiveTerrainStealthEffect(Params);
            NewEffect._Terrain = _Terrain;
            NewEffect._HidesWithoutCover = _HidesWithoutCover;
            NewEffect._UncheckedSneakFeet = _UncheckedSneakFeet;
            NewEffect._FoeDistanceFeet = _FoeDistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTerrainStealthEffect CopyEffect = (PassiveTerrainStealthEffect)Copy;
            _Terrain = CopyEffect._Terrain;
            _HidesWithoutCover = CopyEffect._HidesWithoutCover;
            _UncheckedSneakFeet = CopyEffect._UncheckedSneakFeet;
            _FoeDistanceFeet = CopyEffect._FoeDistanceFeet;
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

        [Category("Stealth")]
        [Description("It can Hide and Sneak there without cover and without being concealed.")]
        [DefaultValue(false)]
        public bool HidesWithoutCover
        {
            get
            {
                return _HidesWithoutCover;
            }

            set
            {
                _HidesWithoutCover = value;
            }
        }

        [Category("Stealth")]
        [Description("A Sneak no longer than this needs no check there, for a character none of its foes detects. 0 for none.")]
        [DefaultValue(0)]
        public int UncheckedSneakFeet
        {
            get
            {
                return _UncheckedSneakFeet;
            }

            set
            {
                _UncheckedSneakFeet = value;
            }
        }

        [Category("Stealth")]
        [Description("A foe this close makes it roll its check all the same.")]
        [DefaultValue(10)]
        public int FoeDistanceFeet
        {
            get
            {
                return _FoeDistanceFeet;
            }

            set
            {
                _FoeDistanceFeet = value;
            }
        }

        #endregion
    }
}
