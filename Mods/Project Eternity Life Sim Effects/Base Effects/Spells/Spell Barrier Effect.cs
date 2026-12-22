using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell raises a barrier where its user places it, as a wall of stone: its shape and size, what it stops, and the Hit Points of its sections
    // (SpellBarrierForm). The spell user places it before casting the spell. Added at the Spell Cast moment; at a higher rank, a later activation with a
    // Spell Cast Rank requirement describes the barrier again.
    public sealed class SpellBarrierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier";

        private SpellBarrierForm.Shapes _Shape = SpellBarrierForm.Shapes.Line;
        private SpellBarrierForm.Shapes _AlternateShape = SpellBarrierForm.Shapes.None;
        private int _MaxLengthFeet = 60;
        private int _RadiusFeet = 0;
        private int _HeightFeet = 10;
        private float _ThicknessFeet = 1f;
        private int _SectionLengthFeet = 10;
        private bool _CanLieFlat = false;
        private bool _IsRoofed = false;
        private bool _NeedsOpenSpace = true;
        private bool _FitsOpenSpace = false;
        private int _PassesNearSpellUserFeet = 0;
        private bool _PushesOutCreatures = false;
        private bool _IsLiving = false;
        private bool _SeesForSpellUser = false;
        private bool _BlocksMovement = true;
        private bool _BlocksEffect = true;
        private SpellBarrierForm.Sights _SightNormal = SpellBarrierForm.Sights.Opaque;
        private SpellBarrierForm.Sights _SightLowLight = SpellBarrierForm.Sights.Opaque;
        private SpellBarrierForm.Sights _SightDarkvision = SpellBarrierForm.Sights.Opaque;
        private SpellBarrierForm.Sights _SightGreaterDarkvision = SpellBarrierForm.Sights.Opaque;
        private int _CoverBonus = 0;
        private string _Look = "Stone";
        private bool _HasHitPoints = false;
        private int _ArmorClass = 10;
        private bool _ArmorClassIsSpellDC = false;
        private int _Hardness = 0;
        private int _HitPoints = 0;
        private int _HitPointsPerHeighten = 0;
        private bool _ImmuneToCriticalHits = true;
        private bool _ImmuneToPrecision = true;
        private string _ImmuneDamageTypes = "";
        private string _WeaknessType = "";
        private int _WeaknessAmount = 0;
        private SpellBarrierForm.Leftovers _DestroyedLeftover = SpellBarrierForm.Leftovers.Nothing;
        private string _NoLeftoverDamageType = "";
        private bool _IsPermanent = false;
        private bool _EndsWhenSectionFalls = false;
        private bool _StopsAmmunition = false;
        private int _ThrownWeaponPenalty = 0;
        private string _FlyerSave = "";

        public SpellBarrierEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Shape = (SpellBarrierForm.Shapes)BR.ReadByte();
            _AlternateShape = (SpellBarrierForm.Shapes)BR.ReadByte();
            _MaxLengthFeet = BR.ReadInt32();
            _RadiusFeet = BR.ReadInt32();
            _HeightFeet = BR.ReadInt32();
            _ThicknessFeet = BR.ReadSingle();
            _SectionLengthFeet = BR.ReadInt32();
            _CanLieFlat = BR.ReadBoolean();
            _IsRoofed = BR.ReadBoolean();
            _NeedsOpenSpace = BR.ReadBoolean();
            _FitsOpenSpace = BR.ReadBoolean();
            _PassesNearSpellUserFeet = BR.ReadInt32();
            _PushesOutCreatures = BR.ReadBoolean();
            _IsLiving = BR.ReadBoolean();
            _SeesForSpellUser = BR.ReadBoolean();
            _BlocksMovement = BR.ReadBoolean();
            _BlocksEffect = BR.ReadBoolean();
            _SightNormal = (SpellBarrierForm.Sights)BR.ReadByte();
            _SightLowLight = (SpellBarrierForm.Sights)BR.ReadByte();
            _SightDarkvision = (SpellBarrierForm.Sights)BR.ReadByte();
            _SightGreaterDarkvision = (SpellBarrierForm.Sights)BR.ReadByte();
            _CoverBonus = BR.ReadInt32();
            _Look = BR.ReadString();
            _HasHitPoints = BR.ReadBoolean();
            _ArmorClass = BR.ReadInt32();
            _ArmorClassIsSpellDC = BR.ReadBoolean();
            _Hardness = BR.ReadInt32();
            _HitPoints = BR.ReadInt32();
            _HitPointsPerHeighten = BR.ReadInt32();
            _ImmuneToCriticalHits = BR.ReadBoolean();
            _ImmuneToPrecision = BR.ReadBoolean();
            _ImmuneDamageTypes = BR.ReadString();
            _WeaknessType = BR.ReadString();
            _WeaknessAmount = BR.ReadInt32();
            _DestroyedLeftover = (SpellBarrierForm.Leftovers)BR.ReadByte();
            _NoLeftoverDamageType = BR.ReadString();
            _IsPermanent = BR.ReadBoolean();
            _EndsWhenSectionFalls = BR.ReadBoolean();
            _StopsAmmunition = BR.ReadBoolean();
            _ThrownWeaponPenalty = BR.ReadInt32();
            _FlyerSave = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Shape);
            BW.Write((byte)_AlternateShape);
            BW.Write(_MaxLengthFeet);
            BW.Write(_RadiusFeet);
            BW.Write(_HeightFeet);
            BW.Write(_ThicknessFeet);
            BW.Write(_SectionLengthFeet);
            BW.Write(_CanLieFlat);
            BW.Write(_IsRoofed);
            BW.Write(_NeedsOpenSpace);
            BW.Write(_FitsOpenSpace);
            BW.Write(_PassesNearSpellUserFeet);
            BW.Write(_PushesOutCreatures);
            BW.Write(_IsLiving);
            BW.Write(_SeesForSpellUser);
            BW.Write(_BlocksMovement);
            BW.Write(_BlocksEffect);
            BW.Write((byte)_SightNormal);
            BW.Write((byte)_SightLowLight);
            BW.Write((byte)_SightDarkvision);
            BW.Write((byte)_SightGreaterDarkvision);
            BW.Write(_CoverBonus);
            BW.Write(_Look);
            BW.Write(_HasHitPoints);
            BW.Write(_ArmorClass);
            BW.Write(_ArmorClassIsSpellDC);
            BW.Write(_Hardness);
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerHeighten);
            BW.Write(_ImmuneToCriticalHits);
            BW.Write(_ImmuneToPrecision);
            BW.Write(_ImmuneDamageTypes);
            BW.Write(_WeaknessType);
            BW.Write(_WeaknessAmount);
            BW.Write((byte)_DestroyedLeftover);
            BW.Write(_NoLeftoverDamageType);
            BW.Write(_IsPermanent);
            BW.Write(_EndsWhenSectionFalls);
            BW.Write(_StopsAmmunition);
            BW.Write(_ThrownWeaponPenalty);
            BW.Write(_FlyerSave);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellBarrierForm Barrier = Params.SpellCastContext.Barrier;
            Barrier.Shape = _Shape;
            Barrier.AlternateShape = _AlternateShape;
            Barrier.MaxLengthFeet = _MaxLengthFeet;
            Barrier.RadiusFeet = _RadiusFeet;
            Barrier.HeightFeet = _HeightFeet;
            Barrier.ThicknessFeet = _ThicknessFeet;
            Barrier.SectionLengthFeet = _SectionLengthFeet;
            Barrier.CanLieFlat = _CanLieFlat;
            Barrier.IsRoofed = _IsRoofed;
            Barrier.NeedsOpenSpace = _NeedsOpenSpace;
            Barrier.FitsOpenSpace = _FitsOpenSpace;
            Barrier.PassesNearSpellUserFeet = _PassesNearSpellUserFeet;
            Barrier.PushesOutCreatures = _PushesOutCreatures;
            Barrier.IsLiving = _IsLiving;
            Barrier.SeesForSpellUser = _SeesForSpellUser;
            Barrier.BlocksMovement = _BlocksMovement;
            Barrier.BlocksEffect = _BlocksEffect;
            Barrier.SightNormal = _SightNormal;
            Barrier.SightLowLight = _SightLowLight;
            Barrier.SightDarkvision = _SightDarkvision;
            Barrier.SightGreaterDarkvision = _SightGreaterDarkvision;
            Barrier.CoverBonus = _CoverBonus;
            Barrier.Look = _Look;
            Barrier.HasHitPoints = _HasHitPoints;
            Barrier.ArmorClass = _ArmorClass;
            Barrier.ArmorClassIsSpellDC = _ArmorClassIsSpellDC;
            Barrier.Hardness = _Hardness;
            Barrier.HitPoints = _HitPoints;
            Barrier.HitPointsPerHeighten = _HitPointsPerHeighten;
            Barrier.ImmuneToCriticalHits = _ImmuneToCriticalHits;
            Barrier.ImmuneToPrecision = _ImmuneToPrecision;
            Barrier.ImmuneDamageTypes = _ImmuneDamageTypes;
            Barrier.WeaknessType = _WeaknessType;
            Barrier.WeaknessAmount = _WeaknessAmount;
            Barrier.DestroyedLeftover = _DestroyedLeftover;
            Barrier.NoLeftoverDamageType = _NoLeftoverDamageType;
            Barrier.IsPermanent = _IsPermanent;
            Barrier.EndsWhenSectionFalls = _EndsWhenSectionFalls;
            Barrier.StopsAmmunition = _StopsAmmunition;
            Barrier.ThrownWeaponPenalty = _ThrownWeaponPenalty;
            Barrier.FlyerSave = _FlyerSave;

            return "Barrier";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierEffect NewEffect = new SpellBarrierEffect(Params);

            NewEffect._Shape = _Shape;
            NewEffect._AlternateShape = _AlternateShape;
            NewEffect._MaxLengthFeet = _MaxLengthFeet;
            NewEffect._RadiusFeet = _RadiusFeet;
            NewEffect._HeightFeet = _HeightFeet;
            NewEffect._ThicknessFeet = _ThicknessFeet;
            NewEffect._SectionLengthFeet = _SectionLengthFeet;
            NewEffect._CanLieFlat = _CanLieFlat;
            NewEffect._IsRoofed = _IsRoofed;
            NewEffect._NeedsOpenSpace = _NeedsOpenSpace;
            NewEffect._FitsOpenSpace = _FitsOpenSpace;
            NewEffect._PassesNearSpellUserFeet = _PassesNearSpellUserFeet;
            NewEffect._PushesOutCreatures = _PushesOutCreatures;
            NewEffect._IsLiving = _IsLiving;
            NewEffect._SeesForSpellUser = _SeesForSpellUser;
            NewEffect._BlocksMovement = _BlocksMovement;
            NewEffect._BlocksEffect = _BlocksEffect;
            NewEffect._SightNormal = _SightNormal;
            NewEffect._SightLowLight = _SightLowLight;
            NewEffect._SightDarkvision = _SightDarkvision;
            NewEffect._SightGreaterDarkvision = _SightGreaterDarkvision;
            NewEffect._CoverBonus = _CoverBonus;
            NewEffect._Look = _Look;
            NewEffect._HasHitPoints = _HasHitPoints;
            NewEffect._ArmorClass = _ArmorClass;
            NewEffect._ArmorClassIsSpellDC = _ArmorClassIsSpellDC;
            NewEffect._Hardness = _Hardness;
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerHeighten = _HitPointsPerHeighten;
            NewEffect._ImmuneToCriticalHits = _ImmuneToCriticalHits;
            NewEffect._ImmuneToPrecision = _ImmuneToPrecision;
            NewEffect._ImmuneDamageTypes = _ImmuneDamageTypes;
            NewEffect._WeaknessType = _WeaknessType;
            NewEffect._WeaknessAmount = _WeaknessAmount;
            NewEffect._DestroyedLeftover = _DestroyedLeftover;
            NewEffect._NoLeftoverDamageType = _NoLeftoverDamageType;
            NewEffect._IsPermanent = _IsPermanent;
            NewEffect._EndsWhenSectionFalls = _EndsWhenSectionFalls;
            NewEffect._StopsAmmunition = _StopsAmmunition;
            NewEffect._ThrownWeaponPenalty = _ThrownWeaponPenalty;
            NewEffect._FlyerSave = _FlyerSave;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierEffect CopyEffect = (SpellBarrierEffect)Copy;

            _Shape = CopyEffect._Shape;
            _AlternateShape = CopyEffect._AlternateShape;
            _MaxLengthFeet = CopyEffect._MaxLengthFeet;
            _RadiusFeet = CopyEffect._RadiusFeet;
            _HeightFeet = CopyEffect._HeightFeet;
            _ThicknessFeet = CopyEffect._ThicknessFeet;
            _SectionLengthFeet = CopyEffect._SectionLengthFeet;
            _CanLieFlat = CopyEffect._CanLieFlat;
            _IsRoofed = CopyEffect._IsRoofed;
            _NeedsOpenSpace = CopyEffect._NeedsOpenSpace;
            _FitsOpenSpace = CopyEffect._FitsOpenSpace;
            _PassesNearSpellUserFeet = CopyEffect._PassesNearSpellUserFeet;
            _PushesOutCreatures = CopyEffect._PushesOutCreatures;
            _IsLiving = CopyEffect._IsLiving;
            _SeesForSpellUser = CopyEffect._SeesForSpellUser;
            _BlocksMovement = CopyEffect._BlocksMovement;
            _BlocksEffect = CopyEffect._BlocksEffect;
            _SightNormal = CopyEffect._SightNormal;
            _SightLowLight = CopyEffect._SightLowLight;
            _SightDarkvision = CopyEffect._SightDarkvision;
            _SightGreaterDarkvision = CopyEffect._SightGreaterDarkvision;
            _CoverBonus = CopyEffect._CoverBonus;
            _Look = CopyEffect._Look;
            _HasHitPoints = CopyEffect._HasHitPoints;
            _ArmorClass = CopyEffect._ArmorClass;
            _ArmorClassIsSpellDC = CopyEffect._ArmorClassIsSpellDC;
            _Hardness = CopyEffect._Hardness;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerHeighten = CopyEffect._HitPointsPerHeighten;
            _ImmuneToCriticalHits = CopyEffect._ImmuneToCriticalHits;
            _ImmuneToPrecision = CopyEffect._ImmuneToPrecision;
            _ImmuneDamageTypes = CopyEffect._ImmuneDamageTypes;
            _WeaknessType = CopyEffect._WeaknessType;
            _WeaknessAmount = CopyEffect._WeaknessAmount;
            _DestroyedLeftover = CopyEffect._DestroyedLeftover;
            _NoLeftoverDamageType = CopyEffect._NoLeftoverDamageType;
            _IsPermanent = CopyEffect._IsPermanent;
            _EndsWhenSectionFalls = CopyEffect._EndsWhenSectionFalls;
            _StopsAmmunition = CopyEffect._StopsAmmunition;
            _ThrownWeaponPenalty = CopyEffect._ThrownWeaponPenalty;
            _FlyerSave = CopyEffect._FlyerSave;
        }

        #region Properties

        [Category("Shape")]
        [Description("Line, Path (straight lines the spell user joins), Ring around a point, Hemisphere, a dome over a point, Square around a point, Pillar, a solid column filling the circle around a point, Clinging to the creature a save or an attack puts it on (one section that stops nothing),  or Cage around the creature a save puts in it (Spell Barrier On Degree).")]
        [DefaultValue(SpellBarrierForm.Shapes.Line)]
        public SpellBarrierForm.Shapes Shape
        {
            get
            {
                return _Shape;
            }
            set
            {
                _Shape = value;
            }
        }

        [Category("Shape")]
        [Description("The other shape the spell user can raise the barrier in instead, around a point with the radius, as a Ring for a wall of fire. None for no other shape.")]
        [DefaultValue(SpellBarrierForm.Shapes.None)]
        public SpellBarrierForm.Shapes AlternateShape
        {
            get
            {
                return _AlternateShape;
            }
            set
            {
                _AlternateShape = value;
            }
        }

        [Category("Shape")]
        [Description("The longest a line or a path can be.")]
        [DefaultValue(60)]
        public int MaxLengthFeet
        {
            get
            {
                return _MaxLengthFeet;
            }
            set
            {
                _MaxLengthFeet = value;
            }
        }

        [Category("Shape")]
        [Description("The radius of a ring or a hemisphere, or half the side of a square.")]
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

        [Category("Shape")]
        [Description("How high the barrier stands. 0 for a cage a little higher than the creature in it.")]
        [DefaultValue(10)]
        public int HeightFeet
        {
            get
            {
                return _HeightFeet;
            }
            set
            {
                _HeightFeet = value;
            }
        }

        [Category("Shape")]
        [Description("How thick the barrier is: 0.0833 for an inch.")]
        [DefaultValue(1f)]
        public float ThicknessFeet
        {
            get
            {
                return _ThicknessFeet;
            }
            set
            {
                _ThicknessFeet = value;
            }
        }

        [Category("Shape")]
        [Description("The length of each section along the barrier, which has its own Hit Points.")]
        [DefaultValue(10)]
        public int SectionLengthFeet
        {
            get
            {
                return _SectionLengthFeet;
            }
            set
            {
                _SectionLengthFeet = value;
            }
        }

        [Category("Shape")]
        [Description("True when the spell user can lay a line of the barrier flat between its two ends, as a bridge, or as stairs when one end is higher; its height is then its width.")]
        [DefaultValue(false)]
        public bool CanLieFlat
        {
            get
            {
                return _CanLieFlat;
            }
            set
            {
                _CanLieFlat = value;
            }
        }

        [Category("Shape")]
        [Description("True when a square or a cage closes on top as well, as a hollow cube.")]
        [DefaultValue(false)]
        public bool IsRoofed
        {
            get
            {
                return _IsRoofed;
            }
            set
            {
                _IsRoofed = value;
            }
        }

        [Category("Shape")]
        [Description("True when the spell is lost if the barrier would pass through a creature or something solid.")]
        [DefaultValue(true)]
        public bool NeedsOpenSpace
        {
            get
            {
                return _NeedsOpenSpace;
            }
            set
            {
                _NeedsOpenSpace = value;
            }
        }

        [Category("Shape")]
        [Description("True when a barrier that would pass through a creature or something solid shrinks to fit the open space instead of being lost.")]
        [DefaultValue(false)]
        public bool FitsOpenSpace
        {
            get
            {
                return _FitsOpenSpace;
            }
            set
            {
                _FitsOpenSpace = value;
            }
        }

        [Category("Shape")]
        [Description("The barrier must pass within this distance of the spell user. 0 when it can stand anywhere in range.")]
        [DefaultValue(0)]
        public int PassesNearSpellUserFeet
        {
            get
            {
                return _PassesNearSpellUserFeet;
            }
            set
            {
                _PassesNearSpellUserFeet = value;
            }
        }

        [Category("Shape")]
        [Description("True when the creatures standing where the barrier rises are pushed out of it once what the spell does to them is rolled, as by a rising stalagmite.")]
        [DefaultValue(false)]
        public bool PushesOutCreatures
        {
            get
            {
                return _PushesOutCreatures;
            }
            set
            {
                _PushesOutCreatures = value;
            }
        }

        [Category("Sections")]
        [Description("True when the barrier is alive, as a wall of flesh: healing spells can be cast at its sections to mend them.")]
        [DefaultValue(false)]
        public bool IsLiving
        {
            get
            {
                return _IsLiving;
            }
            set
            {
                _IsLiving = value;
            }
        }

        [Category("Barrier")]
        [Description("True when the spell user sees as from each standing section of the barrier, as through the eyes of a wall of flesh.")]
        [DefaultValue(false)]
        public bool SeesForSpellUser
        {
            get
            {
                return _SeesForSpellUser;
            }
            set
            {
                _SeesForSpellUser = value;
            }
        }

        [Category("Barrier")]
        [Description("True when creatures can't pass through the barrier.")]
        [DefaultValue(true)]
        public bool BlocksMovement
        {
            get
            {
                return _BlocksMovement;
            }
            set
            {
                _BlocksMovement = value;
            }
        }

        [Category("Barrier")]
        [Description("True when attacks and spells can't pass through the barrier.")]
        [DefaultValue(true)]
        public bool BlocksEffect
        {
            get
            {
                return _BlocksEffect;
            }
            set
            {
                _BlocksEffect = value;
            }
        }

        [Category("Sight")]
        [Description("What a creature with normal vision sees through the barrier: Clear, Concealing or Opaque.")]
        [DefaultValue(SpellBarrierForm.Sights.Opaque)]
        public SpellBarrierForm.Sights SightNormal
        {
            get
            {
                return _SightNormal;
            }
            set
            {
                _SightNormal = value;
            }
        }

        [Category("Sight")]
        [Description("What a creature with low-light vision sees through the barrier.")]
        [DefaultValue(SpellBarrierForm.Sights.Opaque)]
        public SpellBarrierForm.Sights SightLowLight
        {
            get
            {
                return _SightLowLight;
            }
            set
            {
                _SightLowLight = value;
            }
        }

        [Category("Sight")]
        [Description("What a creature with darkvision sees through the barrier.")]
        [DefaultValue(SpellBarrierForm.Sights.Opaque)]
        public SpellBarrierForm.Sights SightDarkvision
        {
            get
            {
                return _SightDarkvision;
            }
            set
            {
                _SightDarkvision = value;
            }
        }

        [Category("Sight")]
        [Description("What a creature with greater darkvision sees through the barrier.")]
        [DefaultValue(SpellBarrierForm.Sights.Opaque)]
        public SpellBarrierForm.Sights SightGreaterDarkvision
        {
            get
            {
                return _SightGreaterDarkvision;
            }
            set
            {
                _SightGreaterDarkvision = value;
            }
        }

        [Category("Barrier")]
        [Description("The circumstance bonus to AC the barrier gives against effects across it: 1 for lesser cover, 2 for standard, 4 for greater.")]
        [DefaultValue(0)]
        public int CoverBonus
        {
            get
            {
                return _CoverBonus;
            }
            set
            {
                _CoverBonus = value;
            }
        }

        [Category("Barrier")]
        [Description("The look of the barrier in the world, as Stone, Ice, Fire, Thorns, Force, Shadow, Light, Glass, Hedge, Metal, Wind, Bone or Flesh.")]
        [DefaultValue("Stone")]
        public string Look
        {
            get
            {
                return _Look;
            }
            set
            {
                _Look = value;
            }
        }

        [Category("Sections")]
        [Description("True when each section has Hit Points and can be attacked.")]
        [DefaultValue(false)]
        public bool HasHitPoints
        {
            get
            {
                return _HasHitPoints;
            }
            set
            {
                _HasHitPoints = value;
            }
        }

        [Category("Sections")]
        [Description("The AC of each section.")]
        [DefaultValue(10)]
        public int ArmorClass
        {
            get
            {
                return _ArmorClass;
            }
            set
            {
                _ArmorClass = value;
            }
        }

        [Category("Sections")]
        [Description("True when the AC of each section is the spell DC instead.")]
        [DefaultValue(false)]
        public bool ArmorClassIsSpellDC
        {
            get
            {
                return _ArmorClassIsSpellDC;
            }
            set
            {
                _ArmorClassIsSpellDC = value;
            }
        }

        [Category("Sections")]
        [Description("The Hardness of each section.")]
        [DefaultValue(0)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }
            set
            {
                _Hardness = value;
            }
        }

        [Category("Sections")]
        [Description("The Hit Points of each section.")]
        [DefaultValue(0)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }
            set
            {
                _HitPoints = value;
            }
        }

        [Category("Sections")]
        [Description("The Hit Points each section gains for each step the spell is heightened.")]
        [DefaultValue(0)]
        public int HitPointsPerHeighten
        {
            get
            {
                return _HitPointsPerHeighten;
            }
            set
            {
                _HitPointsPerHeighten = value;
            }
        }

        [Category("Sections")]
        [Description("True when a critical hit deals a section no more damage.")]
        [DefaultValue(true)]
        public bool ImmuneToCriticalHits
        {
            get
            {
                return _ImmuneToCriticalHits;
            }
            set
            {
                _ImmuneToCriticalHits = value;
            }
        }

        [Category("Sections")]
        [Description("True when precision damage doesn't damage a section.")]
        [DefaultValue(true)]
        public bool ImmuneToPrecision
        {
            get
            {
                return _ImmuneToPrecision;
            }
            set
            {
                _ImmuneToPrecision = value;
            }
        }

        [Category("Sections")]
        [Description("The damage types, separated by |, that don't damage a section, as Cold.")]
        [DefaultValue("")]
        public string ImmuneDamageTypes
        {
            get
            {
                return _ImmuneDamageTypes;
            }
            set
            {
                _ImmuneDamageTypes = value;
            }
        }

        [Category("Sections")]
        [Description("The damage type a section is weak to, as Fire. Empty for none.")]
        [DefaultValue("")]
        public string WeaknessType
        {
            get
            {
                return _WeaknessType;
            }
            set
            {
                _WeaknessType = value;
            }
        }

        [Category("Sections")]
        [Description("The weakness of a section to that damage type.")]
        [DefaultValue(0)]
        public int WeaknessAmount
        {
            get
            {
                return _WeaknessAmount;
            }
            set
            {
                _WeaknessAmount = value;
            }
        }

        [Category("Sections")]
        [Description("What a destroyed section leaves: Nothing, or DifficultTerrain, as rubble.")]
        [DefaultValue(SpellBarrierForm.Leftovers.Nothing)]
        public SpellBarrierForm.Leftovers DestroyedLeftover
        {
            get
            {
                return _DestroyedLeftover;
            }
            set
            {
                _DestroyedLeftover = value;
            }
        }

        [Category("Sections")]
        [Description("A section destroyed by this damage type leaves nothing, as ice melted by Fire. Empty when every destroyed section leaves the same.")]
        [DefaultValue("")]
        public string NoLeftoverDamageType
        {
            get
            {
                return _NoLeftoverDamageType;
            }
            set
            {
                _NoLeftoverDamageType = value;
            }
        }

        [Category("Barrier")]
        [Description("True when the barrier stays as part of the world once the encounter is over, as a wall of stone.")]
        [DefaultValue(false)]
        public bool IsPermanent
        {
            get
            {
                return _IsPermanent;
            }
            set
            {
                _IsPermanent = value;
            }
        }

        [Category("Barrier")]
        [Description("True when the spell ends once one of the sections falls, as a cage that breaks open.")]
        [DefaultValue(false)]
        public bool EndsWhenSectionFalls
        {
            get
            {
                return _EndsWhenSectionFalls;
            }
            set
            {
                _EndsWhenSectionFalls = value;
            }
        }

        [Category("Barrier")]
        [Description("True when the ammunition of physical ranged attacks, as arrows, can't pass through the barrier, as a wall of wind.")]
        [DefaultValue(false)]
        public bool StopsAmmunition
        {
            get
            {
                return _StopsAmmunition;
            }
            set
            {
                _StopsAmmunition = value;
            }
        }

        [Category("Barrier")]
        [Description("The circumstance penalty to the attack of a thrown weapon that passes through the barrier.")]
        [DefaultValue(0)]
        public int ThrownWeaponPenalty
        {
            get
            {
                return _ThrownWeaponPenalty;
            }
            set
            {
                _ThrownWeaponPenalty = value;
            }
        }

        [Category("Barrier")]
        [Description("The save a creature makes once per turn to fly through the barrier, as Fortitude for a wall of wind: a critical success flies through, a success flies through as through difficult terrain, a failure stops at the barrier, a critical failure is also pushed back 10 feet. Empty when flyers pass freely.")]
        [DefaultValue("")]
        public string FlyerSave
        {
            get
            {
                return _FlyerSave;
            }
            set
            {
                _FlyerSave = value;
            }
        }

        #endregion
    }
}
