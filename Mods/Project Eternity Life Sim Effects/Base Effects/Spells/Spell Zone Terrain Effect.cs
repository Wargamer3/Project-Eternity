using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which creatures the difficult terrain of the last zone added to the spell slows, and in which moves, as ash that slows only flyers, or ice its user strides along freely.
    // Added after the Spell Zone effect.
    public sealed class SpellZoneTerrainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Terrain";

        private SpellZoneTerrain.SlowedCreatures _SlowedCreature = SpellZoneTerrain.SlowedCreatures.Everyone;
        private SpellZoneTerrain.SlowedMoves _SlowedMove = SpellZoneTerrain.SlowedMoves.Ground;

        public SpellZoneTerrainEffect()
            : base(Name, false)
        {
        }

        public SpellZoneTerrainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SlowedCreature = (SpellZoneTerrain.SlowedCreatures)BR.ReadByte();
            _SlowedMove = (SpellZoneTerrain.SlowedMoves)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_SlowedCreature);
            BW.Write((byte)_SlowedMove);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Terrain = new SpellZoneTerrain(_SlowedCreature, _SlowedMove);
            }

            return "Zone terrain";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneTerrainEffect NewEffect = new SpellZoneTerrainEffect(Params);

            NewEffect._SlowedCreature = _SlowedCreature;
            NewEffect._SlowedMove = _SlowedMove;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneTerrainEffect CopyEffect = (SpellZoneTerrainEffect)Copy;

            _SlowedCreature = CopyEffect._SlowedCreature;
            _SlowedMove = CopyEffect._SlowedMove;
        }

        #region Properties

        [Category("Zone")]
        [Description("Everyone, every creature but the spell user, or every creature but the spell user and its allies.")]
        [DefaultValue(SpellZoneTerrain.SlowedCreatures.Everyone)]
        public SpellZoneTerrain.SlowedCreatures SlowedCreature
        {
            get
            {
                return _SlowedCreature;
            }
            set
            {
                _SlowedCreature = value;
            }
        }

        [Category("Zone")]
        [Description("Moves on the ground, flights, or both.")]
        [DefaultValue(SpellZoneTerrain.SlowedMoves.Ground)]
        public SpellZoneTerrain.SlowedMoves SlowedMove
        {
            get
            {
                return _SlowedMove;
            }
            set
            {
                _SlowedMove = value;
            }
        }

        #endregion
    }
}
