using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Leaves the area of the spell on the field while the spell lasts, or an emanation that follows its user.
    // The skills of the spell act on the creatures in it at the Spell Zone Enter, Spell Zone Turn Start and Spell Zone Turn End moments.
    // The zone can also give what the spell gives to the creatures standing in it that the spell can affect, while they stand in it.
    public sealed class SpellZoneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone";

        private bool _FollowsSpellUser = false;
        private int _RadiusFeet = 0;
        private int _SustainedRadiusFeet = 0;
        private int _RadiusIncreasePerSustainFeet = 0;
        private int _MaxRadiusFeet = 0;
        private int _DifficultTerrain = 0;
        private bool _AffectsCreaturesInside = false;
        private string _When = "";
        private bool _CoversTargetSpace = false;
        private int _AroundTargetFeet = 0;
        private bool _Conceals = false;
        private SpellZone.EntryLimits _EntryLimit = SpellZone.EntryLimits.OncePerRound;
        private bool _ActsOncePerTurn = false;

        public SpellZoneEffect()
            : base(Name, false)
        {
        }

        public SpellZoneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FollowsSpellUser = BR.ReadBoolean();
            _RadiusFeet = BR.ReadInt32();
            _SustainedRadiusFeet = BR.ReadInt32();
            _RadiusIncreasePerSustainFeet = BR.ReadInt32();
            _MaxRadiusFeet = BR.ReadInt32();
            _DifficultTerrain = BR.ReadInt32();
            _AffectsCreaturesInside = BR.ReadBoolean();
            _When = BR.ReadString();
            _CoversTargetSpace = BR.ReadBoolean();
            _AroundTargetFeet = BR.ReadInt32();
            _Conceals = BR.ReadBoolean();
            _EntryLimit = (SpellZone.EntryLimits)BR.ReadByte();
            _ActsOncePerTurn = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FollowsSpellUser);
            BW.Write(_RadiusFeet);
            BW.Write(_SustainedRadiusFeet);
            BW.Write(_RadiusIncreasePerSustainFeet);
            BW.Write(_MaxRadiusFeet);
            BW.Write(_DifficultTerrain);
            BW.Write(_AffectsCreaturesInside);
            BW.Write(_When);
            BW.Write(_CoversTargetSpace);
            BW.Write(_AroundTargetFeet);
            BW.Write(_Conceals);
            BW.Write((byte)_EntryLimit);
            BW.Write(_ActsOncePerTurn);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            SpellZoneRules Rules = new SpellZoneRules(_DifficultTerrain, _AffectsCreaturesInside, _Conceals, _EntryLimit, _ActsOncePerTurn);
            if (_FollowsSpellUser)
            {
                int ZoneRadiusFeet = _RadiusFeet;
                if (ZoneRadiusFeet == 0)
                {
                    ZoneRadiusFeet = SpellCastContext.AreaFeet;
                }

                AddZone(new SpellZone(LastingSpell, ZoneRadiusFeet, _SustainedRadiusFeet, _RadiusIncreasePerSustainFeet, _MaxRadiusFeet, Rules));
                return "Emanation " + ZoneRadiusFeet + " feet";
            }

            SpellAim ZoneAim = LastingSpell.SourceCastableSpell.Aim;
            if (ZoneAim != null && ZoneAim.Lines != null)
            {
                AddZone(new SpellZone(LastingSpell, new SpellAnchorLines(ZoneAim.Lines), Rules));
                return "Zone of lines";
            }

            // The cast is checked before its target is chosen, such as to list its options: the area has no place yet.
            PlayerCharacter ZoneTarget = SpellCastContext.Target;
            if (SpellCastContext.Area == Spell.Areas.Emanation)
            {
                // An emanation is placed around its user, which leaves it behind as it moves.
                ZoneTarget = LastingSpell.SpellUser;
            }

            // An area aimed at a point of the ground has no creature either.
            bool IsAimedAtPoint = ZoneAim != null && !_CoversTargetSpace;
            if (ZoneTarget == null && !IsAimedAtPoint)
            {
                return "Zone";
            }

            SpellDamageArea PlacedArea = LastingSpell.SourceCastableSpell.CreateDamageArea(ZoneTarget, SpellCastContext);
            if (_CoversTargetSpace)
            {
                PlacedArea = new SpellDamageArea(CombatFrame.FrameOf(ZoneTarget), ZoneTarget.Position, ZoneTarget.CreatureSize.GetSpaceRadiusUnits() + PracticeMath.ToUnits(_AroundTargetFeet));
            }

            AddZone(new SpellZone(LastingSpell, PlacedArea, SpellCastContext.AreaFeet, _RadiusIncreasePerSustainFeet, _MaxRadiusFeet, Rules));
            return "Zone";
        }

        // The zone lasts from the cast, or waits for the result of the attack or the save against the target, such as acid that splashes only on a hit.
        private void AddZone(SpellZone MadeZone)
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.LatestZone = MadeZone;
            if (_When.Length > 0)
            {
                SpellCastContext.LastingSpell.PlacesZonesOnResult = true;
                SpellCastContext.Outcome.ListZonePlacement.Add(new SpellZonePlacement(_When, MadeZone));
            }
            else
            {
                SpellCastContext.LastingSpell.ListZone.Add(MadeZone);
            }
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneEffect NewEffect = new SpellZoneEffect(Params);
            NewEffect._FollowsSpellUser = _FollowsSpellUser;
            NewEffect._RadiusFeet = _RadiusFeet;
            NewEffect._SustainedRadiusFeet = _SustainedRadiusFeet;
            NewEffect._DifficultTerrain = _DifficultTerrain;
            NewEffect._AffectsCreaturesInside = _AffectsCreaturesInside;
            NewEffect._MaxRadiusFeet = _MaxRadiusFeet;
            NewEffect._RadiusIncreasePerSustainFeet = _RadiusIncreasePerSustainFeet;
            NewEffect._When = _When;
            NewEffect._CoversTargetSpace = _CoversTargetSpace;
            NewEffect._AroundTargetFeet = _AroundTargetFeet;
            NewEffect._Conceals = _Conceals;
            NewEffect._EntryLimit = _EntryLimit;
            NewEffect._ActsOncePerTurn = _ActsOncePerTurn;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneEffect CopyEffect = (SpellZoneEffect)Copy;
            _FollowsSpellUser = CopyEffect._FollowsSpellUser;
            _RadiusFeet = CopyEffect._RadiusFeet;
            _SustainedRadiusFeet = CopyEffect._SustainedRadiusFeet;
            _DifficultTerrain = CopyEffect._DifficultTerrain;
            _AffectsCreaturesInside = CopyEffect._AffectsCreaturesInside;
            _MaxRadiusFeet = CopyEffect._MaxRadiusFeet;
            _RadiusIncreasePerSustainFeet = CopyEffect._RadiusIncreasePerSustainFeet;
            _When = CopyEffect._When;
            _CoversTargetSpace = CopyEffect._CoversTargetSpace;
            _AroundTargetFeet = CopyEffect._AroundTargetFeet;
            _Conceals = CopyEffect._Conceals;
            _EntryLimit = CopyEffect._EntryLimit;
            _ActsOncePerTurn = CopyEffect._ActsOncePerTurn;
        }

        #region Properties

        [Category("Zone")]
        [Description("True for an emanation around the spell user that moves with it. It leaves the spell user out unless the spell affects its user. False for the area the spell is cast in, which stays where it was placed.")]
        [DefaultValue(false)]
        public bool FollowsSpellUser
        {
            get
            {
                return _FollowsSpellUser;
            }
            set
            {
                _FollowsSpellUser = value;
            }
        }

        [Category("Zone")]
        [Description("Radius of an emanation around the spell user, in feet. 0 for the area of the spell.")]
        [DefaultValue(0)]
        public int RadiusFeet
        {
            get
            {
                return _RadiusFeet;
            }
            set
            {
                _RadiusFeet = value;
            }
        }

        [Category("Zone")]
        [Description("Radius the emanation takes when the user Sustains the spell, and leaves when it Sustains it again. 0 for an emanation that keeps its size.")]
        [DefaultValue(0)]
        public int SustainedRadiusFeet
        {
            get
            {
                return _SustainedRadiusFeet;
            }
            set
            {
                _SustainedRadiusFeet = value;
            }
        }

        [Category("Zone")]
        [Description("Feet the emanation grows each time the user Sustains the spell. 0 for an emanation that does not grow.")]
        [DefaultValue(0)]
        public int RadiusIncreasePerSustainFeet
        {
            get
            {
                return _RadiusIncreasePerSustainFeet;
            }
            set
            {
                _RadiusIncreasePerSustainFeet = value;
            }
        }

        [Category("Zone")]
        [Description("Largest radius a growing emanation reaches, in feet. 0 for an emanation that grows without limit.")]
        [DefaultValue(0)]
        public int MaxRadiusFeet
        {
            get
            {
                return _MaxRadiusFeet;
            }
            set
            {
                _MaxRadiusFeet = value;
            }
        }

        [Category("Zone")]
        [Description("Ground of the zone: 0 for normal ground, 1 for difficult terrain, 2 for greater difficult terrain.")]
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
        [Description("True when the creatures standing in the zone that the spell can affect get what the spell gives, such as a bonus, only while they stand in it. False when the spell gives it to the creatures it affected when it was cast.")]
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
        [Description("The result of the attack or of the save against the target that places the zone, such as Hit for acid that splashes on a hit, or NotCriticalFailure. Empty to place it when the spell is cast.")]
        [DefaultValue("")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Zone")]
        [Description("True when the zone covers the target's space and AroundTargetFeet around it, such as the ground a ray sets on fire, instead of the spell's area.")]
        [DefaultValue(false)]
        public bool CoversTargetSpace
        {
            get
            {
                return _CoversTargetSpace;
            }
            set
            {
                _CoversTargetSpace = value;
            }
        }

        [Category("Zone")]
        [Description("The feet around the target's space that a zone covering it also covers: 5 for the spaces adjacent to the target.")]
        [DefaultValue(0)]
        public int AroundTargetFeet
        {
            get
            {
                return _AroundTargetFeet;
            }
            set
            {
                _AroundTargetFeet = value;
            }
        }

        [Category("Zone")]
        [Description("True when the zone conceals the creatures in it, the spell user included, and those outside from the creatures in it, as smoke.")]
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
        [Description("How often entering the zone affects a creature: once per round, once per move action, or each time.")]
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

        [Category("Zone")]
        [Description("True when the zone acts on a creature once per turn, whether it enters it, starts its turn or ends its turn there.")]
        [DefaultValue(false)]
        public bool ActsOncePerTurn
        {
            get
            {
                return _ActsOncePerTurn;
            }
            set
            {
                _ActsOncePerTurn = value;
            }
        }

        #endregion
    }
}
