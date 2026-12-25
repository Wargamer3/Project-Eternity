using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One named attack of Dark Cloud 2 (a row of Damage_Param_Table, DAMAGE_PARAM): the shape it hits with, whom it hurts, the damage it
    /// starts with, how the target reacts and for how long. Damage entries (_SET_DMG2) and shots name their row; a character file keeps the
    /// rows its script names.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class ActionHit
    {
        /// <summary>
        /// DAMAGE_SHAPE flags: spheres around the first position, capsules to the second, and the halfway point of the last move.
        /// </summary>
        public const int ShapePoint = 1;
        public const int ShapeLine = 2;
        public const int ShapeTrail = 4;

        /// <summary>
        /// DAMAGE_TARGET flags: the side opposite to the owner, the player's side, the monsters.
        /// </summary>
        public const int TargetByOwner = 1;
        public const int TargetPlayer = 2;
        public const int TargetMonster = 4;

        /// <summary>
        /// The DamageKind values Bright Sky 2 tells apart: Max's melee and gun, and monster attacks.
        /// </summary>
        public const int KindMaxMelee = 0;
        public const int KindMaxGun = 1;
        public const int KindMonicaMelee = 4;
        public const int KindRidepodPunch = 11;
        public const int KindRidepodSword = 12;
        public const int KindCheck = 10;
        public const int KindMonster = 20;
        public const int KindCount = 26;

        /// <summary>
        /// DamageHitFlag bits.
        /// </summary>
        public const int HitStun = 1;
        public const int HitKnockdown = 2;
        public const int HitNoStagger = 4;
        public const int HitIgnoreGuard = 8;

        /// <summary>
        /// Status bits: the conditions a hit leaves on who it hurts, damage counted from its highest life or halving its life, holy water (which only hurts
        /// ghosts) and what frees the badge of some monsters.
        /// </summary>
        public const int StatusPoison = 0x4;
        public const int StatusStop = 0x8;
        public const int StatusLifeShare = 0x1000;
        public const int StatusHalfLife = 0x2000;
        public const int StatusStone = 0x8000;
        public const int StatusSlow = 0x10000;
        public const int StatusCurse = 0x20000;
        public const int StatusHolyWater = 0x40000;
        public const int StatusBadgeDrop = 0x80000;
        public const int StatusDry = 0x100000;

        public const int ElementCount = 8;

        /// <summary>
        /// DamageSource: the kind of hit that killed a monster, which decides the weapon its experience goes to (AddExpWeaponParam).
        /// </summary>
        public const int SourceNone = 0;
        public const int SourceMainWeapon = 1;
        public const int SourceSubWeapon = 2;
        public const int SourceItem = 3;
        public const int SourceRidepod = 4;
        public const int SourceGeneric = 8;

        private string _Name;
        private int _Shape;
        private int _Target;
        private int _Kind;
        private int _Damage;
        private bool _IsMultiHit;
        private int _Stagger;
        private int _GuardRate;
        private int _HitFlags;
        private int[] _ArrayElement;
        private int _Source;
        private int _Status;
        private int _StunTime;
        private int _HitCount;

        public ActionHit()
        {
            _Name = string.Empty;
            _Shape = ShapePoint;
            _Target = TargetByOwner;
            _Kind = 0;
            _Damage = 0;
            _IsMultiHit = false;
            _Stagger = 0;
            _GuardRate = 0;
            _HitFlags = 0;
            _ArrayElement = new int[ElementCount];
            _Source = 0;
            _Status = 0;
            _StunTime = 0;
            _HitCount = 1;
        }

        public ActionHit(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Shape = BR.ReadInt32();
            _Target = BR.ReadInt32();
            _Kind = BR.ReadInt32();
            _Damage = BR.ReadInt32();
            _IsMultiHit = BR.ReadBoolean();
            _Stagger = BR.ReadInt32();
            _GuardRate = BR.ReadInt32();
            _HitFlags = BR.ReadInt32();

            _ArrayElement = new int[ElementCount];
            for (int E = 0; E < ElementCount; ++E)
            {
                _ArrayElement[E] = BR.ReadInt32();
            }

            _Source = BR.ReadInt32();
            _Status = BR.ReadInt32();
            _StunTime = BR.ReadInt32();
            _HitCount = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Shape);
            BW.Write(_Target);
            BW.Write(_Kind);
            BW.Write(_Damage);
            BW.Write(_IsMultiHit);
            BW.Write(_Stagger);
            BW.Write(_GuardRate);
            BW.Write(_HitFlags);

            for (int E = 0; E < ElementCount; ++E)
            {
                BW.Write(_ArrayElement[E]);
            }

            BW.Write(_Source);
            BW.Write(_Status);
            BW.Write(_StunTime);
            BW.Write(_HitCount);
        }

        public override string ToString()
        {
            return _Name;
        }

        #region Properties

        [Category("Hit"),
        Description("Name by which damage entries (_SET_DMG2) and shots look the hit up."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Hit"),
        Description("DAMAGE_SHAPE flags: 1 spheres around the first position, 2 capsules to the second, 4 also the halfway point of the last move."),
        DefaultValue(ShapePoint)]
        public int Shape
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

        [Category("Hit"),
        Description("DAMAGE_TARGET flags: 1 the side opposite to the owner (monsters for the player), 2 the player's side, 4 the monsters."),
        DefaultValue(TargetByOwner)]
        public int Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Hit"),
        Description("DamageKind: 0 Max's melee, 1 Max's gun, 20 monster attacks. It picks the hit's reaction, its sound and the monster's damage "
            + "rate (ext_param)."),
        DefaultValue(0)]
        public int Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Damage"),
        Description("Damage the hit starts with, before the attacker's attack replaces it."),
        DefaultValue(0)]
        public int Damage
        {
            get
            {
                return _Damage;
            }
            set
            {
                _Damage = value;
            }
        }

        [Category("Hit"),
        Description("Whether the hit can touch the same character more than once while it is open."),
        DefaultValue(false)]
        public bool IsMultiHit
        {
            get
            {
                return _IsMultiHit;
            }
            set
            {
                _IsMultiHit = value;
            }
        }

        [Category("Reaction"),
        Description("Stagger a hit adds to the target; it flinches once its stagger reaches the limit."),
        DefaultValue(0)]
        public int Stagger
        {
            get
            {
                return _Stagger;
            }
            set
            {
                _Stagger = value;
            }
        }

        [Category("Damage"),
        Description("Percentage of the damage a guarded hit still deals (critical_rate)."),
        DefaultValue(0)]
        public int GuardRate
        {
            get
            {
                return _GuardRate;
            }
            set
            {
                _GuardRate = value;
            }
        }

        [Category("Reaction"),
        Description("DamageHitFlag bits: 1 stuns, 2 knocks down, 4 does not stagger, 8 hits through a guard, 16 charged."),
        DefaultValue(0)]
        public int HitFlags
        {
            get
            {
                return _HitFlags;
            }
            set
            {
                _HitFlags = value;
            }
        }

        [Category("Damage"),
        Description("Element values the hit starts with, before the attacker's weapon replaces them.")]
        public int[] ArrayElement
        {
            get
            {
                return _ArrayElement;
            }
            set
            {
                _ArrayElement = value;
            }
        }

        [Category("Hit"),
        Description("DamageSource: 0 a monster, 1 the main weapon, 2 the sub weapon, 3 an item, 8 a named attack."),
        DefaultValue(0)]
        public int Source
        {
            get
            {
                return _Source;
            }
            set
            {
                _Source = value;
            }
        }

        [Category("Damage"),
        Description("The conditions the hit leaves on who it hurts (poison, stop, goo...) and how it counts its damage."),
        DefaultValue(0)]
        public int Status
        {
            get
            {
                return _Status;
            }
            set
            {
                _Status = value;
            }
        }

        [Category("Reaction"),
        Description("Ticks for which a monster cannot be hurt again; the player waits two, three or seven times as long (guarded, hit, knocked down)."),
        DefaultValue(0)]
        public int StunTime
        {
            get
            {
                return _StunTime;
            }
            set
            {
                _StunTime = value;
            }
        }

        [Category("Damage"),
        Description("Hits the damage is shared over."),
        DefaultValue(1)]
        public int HitCount
        {
            get
            {
                return _HitCount;
            }
            set
            {
                _HitCount = value;
            }
        }

        #endregion
    }
}
