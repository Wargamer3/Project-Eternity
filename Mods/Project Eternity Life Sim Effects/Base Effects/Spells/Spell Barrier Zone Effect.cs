using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A zone along the barrier the spell raises: the ground of its standing sections, as the spaces of a wall of thorns, or of its destroyed ones, as rubble, and as far
    // past them as it reaches, as the creatures adjacent to a wall of light. The skills of the spell act on the creatures in it at the Spell Zone moments, as one
    // that crosses a wall of fire. Added at the Spell Cast moment.
    public sealed class SpellBarrierZoneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Zone";

        private SpellZone.BarrierParts _Sections = SpellZone.BarrierParts.Standing;
        private int _ReachFeet = 0;
        private int _DifficultTerrain = 0;
        private bool _AffectsCreaturesInside = false;
        private bool _Conceals = false;
        private SpellZone.EntryLimits _EntryLimit = SpellZone.EntryLimits.OncePerRound;

        public SpellBarrierZoneEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierZoneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Sections = (SpellZone.BarrierParts)BR.ReadByte();
            _ReachFeet = BR.ReadInt32();
            _DifficultTerrain = BR.ReadInt32();
            _AffectsCreaturesInside = BR.ReadBoolean();
            _Conceals = BR.ReadBoolean();
            _EntryLimit = (SpellZone.EntryLimits)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Sections);
            BW.Write(_ReachFeet);
            BW.Write(_DifficultTerrain);
            BW.Write(_AffectsCreaturesInside);
            BW.Write(_Conceals);
            BW.Write((byte)_EntryLimit);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.ListZone.Add(new SpellZone(LastingSpell, _Sections, PracticeMath.ToUnits(_ReachFeet),
                new SpellZoneRules(_DifficultTerrain, _AffectsCreaturesInside, _Conceals, _EntryLimit, false)));

            return "Barrier zone";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierZoneEffect NewEffect = new SpellBarrierZoneEffect(Params);

            NewEffect._Sections = _Sections;
            NewEffect._ReachFeet = _ReachFeet;
            NewEffect._DifficultTerrain = _DifficultTerrain;
            NewEffect._AffectsCreaturesInside = _AffectsCreaturesInside;
            NewEffect._Conceals = _Conceals;
            NewEffect._EntryLimit = _EntryLimit;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierZoneEffect CopyEffect = (SpellBarrierZoneEffect)Copy;

            _Sections = CopyEffect._Sections;
            _ReachFeet = CopyEffect._ReachFeet;
            _DifficultTerrain = CopyEffect._DifficultTerrain;
            _AffectsCreaturesInside = CopyEffect._AffectsCreaturesInside;
            _Conceals = CopyEffect._Conceals;
            _EntryLimit = CopyEffect._EntryLimit;
        }

        #region Properties

        [Category("Zone")]
        [Description("Standing: along the sections that stand. Destroyed: along the ones destroyed.")]
        [DefaultValue(SpellZone.BarrierParts.Standing)]
        public SpellZone.BarrierParts Sections
        {
            get
            {
                return _Sections;
            }
            set
            {
                _Sections = value;
            }
        }

        [Category("Zone")]
        [Description("How far the zone reaches past the foot of the sections: 0 for their own ground, 5 for the creatures adjacent to them.")]
        [DefaultValue(0)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }
            set
            {
                _ReachFeet = value;
            }
        }

        [Category("Zone")]
        [Description("1 for difficult terrain, 2 for greater difficult terrain, 0 for neither.")]
        [DefaultValue(0)]
        public int DifficultTerrain
        {
            get
            {
                return _DifficultTerrain;
            }
            set
            {
                _DifficultTerrain = value;
            }
        }

        [Category("Zone")]
        [Description("True when the creatures in the zone the spell can affect get what the spell gives while they stand in it, as dazzled.")]
        [DefaultValue(false)]
        public bool AffectsCreaturesInside
        {
            get
            {
                return _AffectsCreaturesInside;
            }
            set
            {
                _AffectsCreaturesInside = value;
            }
        }

        [Category("Zone")]
        [Description("True when the zone conceals the creatures standing in it, and those outside it from them.")]
        [DefaultValue(false)]
        public bool Conceals
        {
            get
            {
                return _Conceals;
            }
            set
            {
                _Conceals = value;
            }
        }

        [Category("Zone")]
        [Description("How often entering the zone runs the Spell Zone Enter moment for a creature: OncePerRound, OncePerMoveAction, as the spaces of a wall of thorns, or None for each time, as a light that dazzles whoever stands beside it.")]
        [DefaultValue(SpellZone.EntryLimits.OncePerRound)]
        public SpellZone.EntryLimits EntryLimit
        {
            get
            {
                return _EntryLimit;
            }
            set
            {
                _EntryLimit = value;
            }
        }

        #endregion
    }
}
