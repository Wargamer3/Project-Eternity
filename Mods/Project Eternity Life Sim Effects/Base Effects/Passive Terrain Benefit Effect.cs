using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character knows one kind of natural terrain: while it is there, the difficult ground of the world, not that of spells, slows it less and its Speeds can be higher.
    // Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveTerrainBenefitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Terrain Benefit";

        private NaturalSurroundings.Terrains _Terrain = NaturalSurroundings.Terrains.Forest;
        private int _IgnoredMoveCost = 1;
        private int _SpeedBonusFeet = 0;
        private int _FlySpeedBonusFeet = 0;

        public PassiveTerrainBenefitEffect()
            : base(Name, false)
        {
        }

        public PassiveTerrainBenefitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Terrain = (NaturalSurroundings.Terrains)BR.ReadByte();
            _IgnoredMoveCost = BR.ReadInt32();
            _SpeedBonusFeet = BR.ReadInt32();
            _FlySpeedBonusFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Terrain);
            BW.Write(_IgnoredMoveCost);
            BW.Write(_SpeedBonusFeet);
            BW.Write(_FlySpeedBonusFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.WildSkills.AddTerrainBenefit(_Terrain, _IgnoredMoveCost, _SpeedBonusFeet, _FlySpeedBonusFeet);
            return "Knows the terrain";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTerrainBenefitEffect NewEffect = new PassiveTerrainBenefitEffect(Params);
            NewEffect._Terrain = _Terrain;
            NewEffect._IgnoredMoveCost = _IgnoredMoveCost;
            NewEffect._SpeedBonusFeet = _SpeedBonusFeet;
            NewEffect._FlySpeedBonusFeet = _FlySpeedBonusFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTerrainBenefitEffect CopyEffect = (PassiveTerrainBenefitEffect)Copy;
            _Terrain = CopyEffect._Terrain;
            _IgnoredMoveCost = CopyEffect._IgnoredMoveCost;
            _SpeedBonusFeet = CopyEffect._SpeedBonusFeet;
            _FlySpeedBonusFeet = CopyEffect._FlySpeedBonusFeet;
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

        [Category("Terrain")]
        [Description("The extra feet per foot moved it ignores: 1 for difficult terrain, 2 for greater difficult terrain too.")]
        [DefaultValue(1)]
        public int IgnoredMoveCost
        {
            get
            {
                return _IgnoredMoveCost;
            }
            set
            {
                _IgnoredMoveCost = value;
            }
        }

        [Category("Speed")]
        [Description("A status bonus to its land Speed there, in feet.")]
        [DefaultValue(0)]
        public int SpeedBonusFeet
        {
            get
            {
                return _SpeedBonusFeet;
            }
            set
            {
                _SpeedBonusFeet = value;
            }
        }

        [Category("Speed")]
        [Description("A status bonus to its fly Speed outdoors, in feet.")]
        [DefaultValue(0)]
        public int FlySpeedBonusFeet
        {
            get
            {
                return _FlySpeedBonusFeet;
            }
            set
            {
                _FlySpeedBonusFeet = value;
            }
        }

        #endregion
    }
}
