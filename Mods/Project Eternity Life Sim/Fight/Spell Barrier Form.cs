namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The barrier a spell raises, gathered from the effects of its Spell Cast moment, as a wall of stone: its shape and size, what it stops, and the Hit Points of
    /// its sections. The spell user places it (BarrierPlacement) before casting, and the cast raises it (SpellBarrier).
    /// </summary>
    public sealed class SpellBarrierForm
    {
        public enum Shapes : byte { None, Line, Path, Ring, Hemisphere, Square, Cage, Pillar, Clinging, Blocks, Bridge }

        // What a creature with a vision sees of what stands on the other side of the barrier: clearly, concealed, or nothing at all.
        public enum Sights : byte { Clear, Concealing, Opaque }

        // What a destroyed section leaves: nothing to cross, or ground that is difficult terrain, such as rubble.
        public enum Leftovers : byte { Nothing, DifficultTerrain }

        // A straight line, a path of straight lines, a ring around a point, a dome over it, a square around a point, a solid pillar filling a circle around a point,
        // as a stalagmite, a cage around the creature a save or an attack puts in it (SpellBarrierRaise), as a hedge prison, or something clinging to that creature,
        // as a vine that crushes it, which stops nothing and can be struck. Blocks are cubes placed one by one, on the ground or in the air. A bridge is a straight path
        // that starts beneath the spell user's feet and that creatures walk on, as wide as the barrier is high.
        public Shapes Shape;
        // The other shape the spell user can raise the barrier in instead, around a point, as a wall of fire raised as a ring. None for no other shape.
        public Shapes AlternateShape;
        // The longest a line or a path can be, and the radius of a ring or a hemisphere, or half the side of a square.
        public int MaxLengthFeet;
        public int RadiusFeet;
        public int HeightFeet;
        public float ThicknessFeet;
        // The length of each section along the barrier. Each one has its own Hit Points and falls on its own.
        public int SectionLengthFeet;
        // How many rounds the barrier stands. 0 for as long as its spell lasts.
        public int DurationRounds;
        // The most blocks the spell user places.
        public int MaxBlocks;
        // A line of the barrier needn't stand upright: the spell user can lay it flat between its two ends, as a bridge, or as stairs when one end is higher.
        // Its height is then its width.
        public bool CanLieFlat;
        // The steepest a bridge rises or falls, in degrees.
        public int MaxTiltDegrees;
        // The only ground the barrier can stand on, by the kinds of ground (SurfaceKind) separated by |, as a trench in soft earth. Empty for any.
        public string AllowedGround;
        // The barrier is dug into the ground instead of standing on it, as a trench.
        public bool IsDug;
        // A square or a cage closes on top as well, as a hollow cube.
        public bool IsRoofed;
        // The barrier must stand in open space: the spell is lost when it would pass through a creature or something solid.
        public bool NeedsOpenSpace;
        // A barrier that would pass through a creature or something solid shrinks to fit the open space instead of being lost.
        public bool FitsOpenSpace;
        // The creatures standing where the barrier rises are pushed out of it, once what the spell does to them is rolled, as by a rising stalagmite.
        public bool PushesOutCreatures;
        // One barrier rises in the middle of each area the cast places, as two trees, instead of where its user would place it.
        public bool StandsInAreas;
        // Only its user and the allies of its user walk on the barrier, as a bridge of moonlight.
        public bool CarriesOnlyAllies;
        // The barrier is alive, as a wall of flesh: healing mends its sections.
        public bool IsLiving;
        // The spell user sees through the barrier as from each of its standing sections, as through the eyes of a wall of flesh.
        public bool SeesForSpellUser;
        // The barrier must pass within this distance of the spell user. 0 when it can stand anywhere in range.
        public int PassesNearSpellUserFeet;
        // The barrier stops creatures, and the effects of the creatures on each side, as a wall of force; a barrier that doesn't stop them can be crossed, as fire.
        public bool BlocksMovement;
        public bool BlocksEffect;
        // What a creature sees through the barrier, by its vision.
        public Sights SightNormal;
        public Sights SightLowLight;
        public Sights SightDarkvision;
        public Sights SightGreaterDarkvision;
        // The circumstance bonus to AC the barrier gives a creature on one side against those on the other: 1 for lesser cover, 2 for standard, 4 for greater.
        public int CoverBonus;
        // The circumstance bonus to AC a creature standing in the space of a standing section gets, when it is small enough to fit in it: a Small or smaller one, or a prone
        // Medium one, as in a small steel shelter. 0 for none.
        public int ShelterCoverBonus;
        // The look of the barrier in the world, as Stone or Fire.
        public string Look;
        // The sections have Hit Points and can be attacked. Their AC is the spell DC, or their own.
        public bool HasHitPoints;
        public int ArmorClass;
        public bool ArmorClassIsSpellDC;
        public int Hardness;
        public int HitPoints;
        public int HitPointsPerHeighten;
        public bool ImmuneToCriticalHits;
        public bool ImmuneToPrecision;
        // The damage types, separated by |, that don't damage the sections, as Cold for ice.
        public string ImmuneDamageTypes;
        public string WeaknessType;
        public int WeaknessAmount;
        public Leftovers DestroyedLeftover;
        // A section destroyed by this damage type leaves nothing, as ice that melts under fire. Empty when every destroyed section leaves the same.
        public string NoLeftoverDamageType;
        // The barrier stays as part of the world once the encounter is over, as a wall of stone.
        public bool IsPermanent;
        // The spell ends once one of the sections falls, as a cage that breaks open.
        public bool EndsWhenSectionFalls;
        // The ammunition of physical ranged attacks can't pass through the barrier, and a thrown weapon that passes through it takes the penalty, as a wall of wind.
        public bool StopsAmmunition;
        public int ThrownWeaponPenalty;
        // The save a creature makes once per turn to fly through the barrier, as Fortitude for a wall of wind (BarrierFlightCrossing). Empty when flyers pass freely.
        public string FlyerSave;

        public SpellBarrierForm()
        {
            AllowedGround = string.Empty;
            Look = string.Empty;
            ImmuneDamageTypes = string.Empty;
            WeaknessType = string.Empty;
            NoLeftoverDamageType = string.Empty;
            FlyerSave = string.Empty;
        }

        public bool IsRequested()
        {
            return Shape != Shapes.None;
        }

        public void Clear()
        {
            Shape = Shapes.None;
            AlternateShape = Shapes.None;
            MaxLengthFeet = 0;
            RadiusFeet = 0;
            HeightFeet = 0;
            ThicknessFeet = 0f;
            SectionLengthFeet = 0;
            MaxBlocks = 0;
            DurationRounds = 0;
            CanLieFlat = false;
            MaxTiltDegrees = 0;
            AllowedGround = string.Empty;
            IsDug = false;
            IsRoofed = false;
            NeedsOpenSpace = false;
            FitsOpenSpace = false;
            PushesOutCreatures = false;
            StandsInAreas = false;
            CarriesOnlyAllies = false;
            IsLiving = false;
            SeesForSpellUser = false;
            PassesNearSpellUserFeet = 0;
            BlocksMovement = false;
            BlocksEffect = false;
            SightNormal = Sights.Clear;
            SightLowLight = Sights.Clear;
            SightDarkvision = Sights.Clear;
            SightGreaterDarkvision = Sights.Clear;
            CoverBonus = 0;
            ShelterCoverBonus = 0;
            Look = string.Empty;
            HasHitPoints = false;
            ArmorClass = 0;
            ArmorClassIsSpellDC = false;
            Hardness = 0;
            HitPoints = 0;
            HitPointsPerHeighten = 0;
            ImmuneToCriticalHits = false;
            ImmuneToPrecision = false;
            ImmuneDamageTypes = string.Empty;
            WeaknessType = string.Empty;
            WeaknessAmount = 0;
            DestroyedLeftover = Leftovers.Nothing;
            NoLeftoverDamageType = string.Empty;
            IsPermanent = false;
            EndsWhenSectionFalls = false;
            StopsAmmunition = false;
            ThrownWeaponPenalty = 0;
            FlyerSave = string.Empty;
        }

        // The spell user places the barrier, before casting the spell; a cage, or what clings to a creature, rises on the creature the save or the attack puts in it.
        public bool IsPlacedByUser()
        {
            return Shape != Shapes.None && !IsRaisedOnCreature(Shape) && !StandsInAreas;
        }

        public static bool IsRaisedOnCreature(Shapes Shape)
        {
            return Shape == Shapes.Cage || Shape == Shapes.Clinging;
        }

        // A barrier around one point, placed by its center.
        public static bool IsAroundPoint(Shapes Shape)
        {
            return Shape == Shapes.Ring || Shape == Shapes.Hemisphere || Shape == Shapes.Square || Shape == Shapes.Pillar;
        }

        // What a creature with the vision sees through the barrier.
        public Sights GetSight(CreatureVision.Visions Vision)
        {
            switch (Vision)
            {
                case CreatureVision.Visions.LowLightVision:
                    return SightLowLight;

                case CreatureVision.Visions.Darkvision:
                    return SightDarkvision;

                case CreatureVision.Visions.GreaterDarkvision:
                    return SightGreaterDarkvision;

                default:
                    return SightNormal;
            }
        }

        // The barrier's own copy: the cast context's form is filled again by the next cast.
        public SpellBarrierForm Copy()
        {
            SpellBarrierForm NewForm = new SpellBarrierForm();
            NewForm.Shape = Shape;
            NewForm.AlternateShape = AlternateShape;
            NewForm.MaxLengthFeet = MaxLengthFeet;
            NewForm.RadiusFeet = RadiusFeet;
            NewForm.HeightFeet = HeightFeet;
            NewForm.ThicknessFeet = ThicknessFeet;
            NewForm.SectionLengthFeet = SectionLengthFeet;
            NewForm.MaxBlocks = MaxBlocks;
            NewForm.DurationRounds = DurationRounds;
            NewForm.CanLieFlat = CanLieFlat;
            NewForm.MaxTiltDegrees = MaxTiltDegrees;
            NewForm.AllowedGround = AllowedGround;
            NewForm.IsDug = IsDug;
            NewForm.IsRoofed = IsRoofed;
            NewForm.NeedsOpenSpace = NeedsOpenSpace;
            NewForm.FitsOpenSpace = FitsOpenSpace;
            NewForm.PushesOutCreatures = PushesOutCreatures;
            NewForm.StandsInAreas = StandsInAreas;
            NewForm.CarriesOnlyAllies = CarriesOnlyAllies;
            NewForm.IsLiving = IsLiving;
            NewForm.SeesForSpellUser = SeesForSpellUser;
            NewForm.PassesNearSpellUserFeet = PassesNearSpellUserFeet;
            NewForm.BlocksMovement = BlocksMovement;
            NewForm.BlocksEffect = BlocksEffect;
            NewForm.SightNormal = SightNormal;
            NewForm.SightLowLight = SightLowLight;
            NewForm.SightDarkvision = SightDarkvision;
            NewForm.SightGreaterDarkvision = SightGreaterDarkvision;
            NewForm.CoverBonus = CoverBonus;
            NewForm.ShelterCoverBonus = ShelterCoverBonus;
            NewForm.Look = Look;
            NewForm.HasHitPoints = HasHitPoints;
            NewForm.ArmorClass = ArmorClass;
            NewForm.ArmorClassIsSpellDC = ArmorClassIsSpellDC;
            NewForm.Hardness = Hardness;
            NewForm.HitPoints = HitPoints;
            NewForm.HitPointsPerHeighten = HitPointsPerHeighten;
            NewForm.ImmuneToCriticalHits = ImmuneToCriticalHits;
            NewForm.ImmuneToPrecision = ImmuneToPrecision;
            NewForm.ImmuneDamageTypes = ImmuneDamageTypes;
            NewForm.WeaknessType = WeaknessType;
            NewForm.WeaknessAmount = WeaknessAmount;
            NewForm.DestroyedLeftover = DestroyedLeftover;
            NewForm.NoLeftoverDamageType = NoLeftoverDamageType;
            NewForm.IsPermanent = IsPermanent;
            NewForm.EndsWhenSectionFalls = EndsWhenSectionFalls;
            NewForm.StopsAmmunition = StopsAmmunition;
            NewForm.ThrownWeaponPenalty = ThrownWeaponPenalty;
            NewForm.FlyerSave = FlyerSave;
            return NewForm;
        }
    }
}
