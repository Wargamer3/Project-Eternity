using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A dungeon monster: its stats, how much damage each attribute and character deals it, and what it leaves behind.
    /// </summary>
    public class Monster : IEffectOwner
    {
        public enum MonsterKinds { Normal = 0, NoLockOn = 2, MimicSmall = 3, MimicLarge = 4 }

        public enum MonsterFamilies { Dinosaur, Undead, Sea, Stone, Plant, Beast, Sky, Metal, Mimic, Mage }

        public const string ContentPath = "Content/Bright Sky/Monsters/";
        public const string FileExtension = ".bsm";

        /// <summary>
        /// A character's body height when its cfg has no BODY_SIZE line (CCharacter::Initialize).
        /// </summary>
        public const float DefaultBodyHeight = 17f;

        /// <summary>
        /// ext_param of base_monster_define: the damage rate of each group of attack kinds (vs_attk_index).
        /// </summary>
        public const int AttackKindRateCount = 12;

        /// <summary>
        /// BASE_MONSTER_TBL's drop_item slots.
        /// </summary>
        public const int DropItemCount = 3;

        /// <summary>
        /// A monster the book of the monsters does not have.
        /// </summary>
        public const int NoBookPage = -1;
        private const int DefaultLifeShareRate = 100;

        /// <summary>
        /// MONSTER_TBL_FLAG bits: hits never make the monster flinch, hits never knock it back.
        /// </summary>
        public const int ReactionNoStagger = 1;
        public const int ReactionNoKnock = 4;

        public readonly string RelativePath;

        private string _Name;
        private MonsterKinds _Kind;
        private MonsterFamilies _Family;
        private string _ModelPath;
        private string _ShadowModelName;
        private List<MonsterAttachment> _ListAttachment;
        private List<MonsterTextureGroup> _ListTextureGroup;
        private string _ScriptPath;
        private int _MaximumHP;
        private int _Defense;
        private int _Hardness;
        private float _CollisionRadius;
        private float _KnockbackScale;
        private float _BodyHeight;
        private int _StatusChance;
        private int _FireRate;
        private int _IceRate;
        private int _ThunderRate;
        private int _WindRate;
        private int _HolyRate;
        private int _ToanDamageRate;
        private int _XiaoDamageRate;
        private int _GoroDamageRate;
        private int _RubyDamageRate;
        private int _UngagaDamageRate;
        private int _OsmondDamageRate;
        private int _ItemDamageRate;
        private int _Abs;
        private int _Money;
        private int _MoneyChance;
        private bool _DropsItems;
        private string _StealItem;
        private string _RareItem;
        private List<MonsterMotion> _ListMotion;
        private List<MonsterShot> _ListShot;
        private int _Number;
        private List<string> _ListMotionName;
        private List<ActionEntryObject> _ListEntryObject;
        private List<ActionHit> _ListHit;
        private int _Attack;
        private float _BodyWidth;
        private int _GuardRate;
        private int _EscapeRate;
        private int _MurderousEscapeRate;
        private int _StaggerLimit;
        private int _RageHits;
        private bool _IsBoss;
        private int _ReactionFlags;
        private bool _CannotBeLifted;
        private int[] _ArrayDropItem;
        private int _BadgeNumber;
        private int _GiftType;
        private int _Grade;
        private int _SwordEffectCount;
        private int _BookArea;
        private int _BookNumber;
        private int _ConditionResists;
        private int _LifeShareRate;
        private int[] _ArrayElementResist;
        private int[] _ArrayAttackKindRate;
        private List<MonsterEffect> _ListEffect;
        private string _SoundBank;
        private List<ActionSoundCue> _ListSoundCue;

        public Monster()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _ModelPath = string.Empty;
            _ShadowModelName = string.Empty;
            _ListAttachment = new List<MonsterAttachment>();
            _ListTextureGroup = new List<MonsterTextureGroup>();
            _ScriptPath = string.Empty;
            _StealItem = string.Empty;
            _RareItem = string.Empty;
            _BodyHeight = DefaultBodyHeight;
            _ListMotion = new List<MonsterMotion>();
            _ListShot = new List<MonsterShot>();
            _ListMotionName = new List<string>();
            _ListEntryObject = new List<ActionEntryObject>();
            _ListHit = new List<ActionHit>();
            _ArrayElementResist = new int[ActionHit.ElementCount];
            _ArrayAttackKindRate = new int[AttackKindRateCount];
            _ListEffect = new List<MonsterEffect>();
            _SoundBank = string.Empty;
            _CannotBeLifted = false;
            _ArrayDropItem = new int[DropItemCount];
            _BadgeNumber = -1;
            _GiftType = -1;
            _BookArea = NoBookPage;
            _BookNumber = NoBookPage;
            _ConditionResists = 0;
            _LifeShareRate = DefaultLifeShareRate;
            _ListSoundCue = new List<ActionSoundCue>();
        }

        /// <summary>
        /// MonsterPath is relative to Content/Bright Sky/Monsters, without the extension.
        /// </summary>
        public Monster(string MonsterPath)
        {
            RelativePath = MonsterPath;

            FileStream FS = new FileStream(ContentPath + MonsterPath + FileExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _ListAttachment = new List<MonsterAttachment>();
            _ListTextureGroup = new List<MonsterTextureGroup>();
            _ListMotion = new List<MonsterMotion>();
            _ListShot = new List<MonsterShot>();
            _ListMotionName = new List<string>();
            _ListEntryObject = new List<ActionEntryObject>();
            _ListHit = new List<ActionHit>();
            _ArrayElementResist = new int[ActionHit.ElementCount];
            _ArrayAttackKindRate = new int[AttackKindRateCount];
            _ListEffect = new List<MonsterEffect>();
            _ListSoundCue = new List<ActionSoundCue>();
            Load(BR);

            BR.Close();
            FS.Close();
        }

        public Monster(BinaryReader BR)
        {
            RelativePath = string.Empty;
            _ListAttachment = new List<MonsterAttachment>();
            _ListTextureGroup = new List<MonsterTextureGroup>();
            _ListMotion = new List<MonsterMotion>();
            _ListShot = new List<MonsterShot>();
            _ListMotionName = new List<string>();
            _ListEntryObject = new List<ActionEntryObject>();
            _ListHit = new List<ActionHit>();
            _ArrayElementResist = new int[ActionHit.ElementCount];
            _ArrayAttackKindRate = new int[AttackKindRateCount];
            _ListEffect = new List<MonsterEffect>();
            _ListSoundCue = new List<ActionSoundCue>();
            Load(BR);
        }

        private void Load(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Kind = (MonsterKinds)BR.ReadByte();
            _Family = (MonsterFamilies)BR.ReadByte();
            _ModelPath = BR.ReadString();

            int ListAttachmentCount = BR.ReadInt32();
            for (int A = 0; A < ListAttachmentCount; ++A)
            {
                _ListAttachment.Add(new MonsterAttachment(BR));
            }

            _ScriptPath = BR.ReadString();
            _MaximumHP = BR.ReadInt32();
            _Defense = BR.ReadInt32();
            _Hardness = BR.ReadInt32();
            _CollisionRadius = BR.ReadSingle();
            _KnockbackScale = BR.ReadSingle();
            _BodyHeight = BR.ReadSingle();
            _StatusChance = BR.ReadInt32();

            _FireRate = BR.ReadInt32();
            _IceRate = BR.ReadInt32();
            _ThunderRate = BR.ReadInt32();
            _WindRate = BR.ReadInt32();
            _HolyRate = BR.ReadInt32();

            _ToanDamageRate = BR.ReadInt32();
            _XiaoDamageRate = BR.ReadInt32();
            _GoroDamageRate = BR.ReadInt32();
            _RubyDamageRate = BR.ReadInt32();
            _UngagaDamageRate = BR.ReadInt32();
            _OsmondDamageRate = BR.ReadInt32();
            _ItemDamageRate = BR.ReadInt32();

            _Abs = BR.ReadInt32();
            _Money = BR.ReadInt32();
            _MoneyChance = BR.ReadInt32();
            _DropsItems = BR.ReadBoolean();
            _StealItem = BR.ReadString();
            _RareItem = BR.ReadString();

            int ListMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionCount; ++M)
            {
                _ListMotion.Add(new MonsterMotion(BR));
            }

            int ListShotCount = BR.ReadInt32();
            for (int S = 0; S < ListShotCount; ++S)
            {
                _ListShot.Add(new MonsterShot(BR));
            }

            _Number = BR.ReadInt32();
            int ListMotionNameCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionNameCount; ++M)
            {
                _ListMotionName.Add(BR.ReadString());
            }

            int ListEntryObjectCount = BR.ReadInt32();
            for (int E = 0; E < ListEntryObjectCount; ++E)
            {
                _ListEntryObject.Add(new ActionEntryObject(BR));
            }

            int ListHitCount = BR.ReadInt32();
            for (int H = 0; H < ListHitCount; ++H)
            {
                _ListHit.Add(new ActionHit(BR));
            }

            _Attack = BR.ReadInt32();
            _BodyWidth = BR.ReadSingle();
            _GuardRate = BR.ReadInt32();
            _EscapeRate = BR.ReadInt32();
            _MurderousEscapeRate = BR.ReadInt32();
            _StaggerLimit = BR.ReadInt32();
            _RageHits = BR.ReadInt32();
            _IsBoss = BR.ReadBoolean();
            _ReactionFlags = BR.ReadInt32();

            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                _ArrayElementResist[E] = BR.ReadInt32();
            }

            for (int K = 0; K < AttackKindRateCount; ++K)
            {
                _ArrayAttackKindRate[K] = BR.ReadInt32();
            }

            int ListEffectCount = BR.ReadInt32();
            for (int E = 0; E < ListEffectCount; ++E)
            {
                _ListEffect.Add(new MonsterEffect(BR));
            }

            _SoundBank = BR.ReadString();
            int ListSoundCueCount = BR.ReadInt32();
            for (int S = 0; S < ListSoundCueCount; ++S)
            {
                _ListSoundCue.Add(new ActionSoundCue(BR));
            }

            _CannotBeLifted = BR.ReadBoolean();

            _ArrayDropItem = new int[DropItemCount];
            for (int D = 0; D < DropItemCount; ++D)
            {
                _ArrayDropItem[D] = BR.ReadInt32();
            }

            _BadgeNumber = BR.ReadInt32();
            _GiftType = BR.ReadInt32();
            _ShadowModelName = BR.ReadString();

            int ListTextureGroupCount = BR.ReadInt32();
            for (int G = 0; G < ListTextureGroupCount; ++G)
            {
                _ListTextureGroup.Add(new MonsterTextureGroup(BR));
            }

            _Grade = BR.ReadInt32();
            _SwordEffectCount = BR.ReadInt32();
            _BookArea = BR.ReadInt32();
            _BookNumber = BR.ReadInt32();
            _ConditionResists = BR.ReadInt32();
            _LifeShareRate = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write((byte)_Kind);
            BW.Write((byte)_Family);
            BW.Write(_ModelPath);

            BW.Write(_ListAttachment.Count);
            foreach (MonsterAttachment ActiveAttachment in _ListAttachment)
            {
                ActiveAttachment.Save(BW);
            }

            BW.Write(_ScriptPath);
            BW.Write(_MaximumHP);
            BW.Write(_Defense);
            BW.Write(_Hardness);
            BW.Write(_CollisionRadius);
            BW.Write(_KnockbackScale);
            BW.Write(_BodyHeight);
            BW.Write(_StatusChance);

            BW.Write(_FireRate);
            BW.Write(_IceRate);
            BW.Write(_ThunderRate);
            BW.Write(_WindRate);
            BW.Write(_HolyRate);

            BW.Write(_ToanDamageRate);
            BW.Write(_XiaoDamageRate);
            BW.Write(_GoroDamageRate);
            BW.Write(_RubyDamageRate);
            BW.Write(_UngagaDamageRate);
            BW.Write(_OsmondDamageRate);
            BW.Write(_ItemDamageRate);

            BW.Write(_Abs);
            BW.Write(_Money);
            BW.Write(_MoneyChance);
            BW.Write(_DropsItems);
            BW.Write(_StealItem);
            BW.Write(_RareItem);

            BW.Write(_ListMotion.Count);
            foreach (MonsterMotion ActiveMotion in _ListMotion)
            {
                ActiveMotion.Save(BW);
            }

            BW.Write(_ListShot.Count);
            foreach (MonsterShot ActiveShot in _ListShot)
            {
                ActiveShot.Save(BW);
            }

            BW.Write(_Number);
            BW.Write(_ListMotionName.Count);
            foreach (string ActiveMotionName in _ListMotionName)
            {
                BW.Write(ActiveMotionName);
            }

            BW.Write(_ListEntryObject.Count);
            foreach (ActionEntryObject ActiveEntryObject in _ListEntryObject)
            {
                ActiveEntryObject.Save(BW);
            }

            BW.Write(_ListHit.Count);
            foreach (ActionHit ActiveHit in _ListHit)
            {
                ActiveHit.Save(BW);
            }

            BW.Write(_Attack);
            BW.Write(_BodyWidth);
            BW.Write(_GuardRate);
            BW.Write(_EscapeRate);
            BW.Write(_MurderousEscapeRate);
            BW.Write(_StaggerLimit);
            BW.Write(_RageHits);
            BW.Write(_IsBoss);
            BW.Write(_ReactionFlags);

            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                BW.Write(_ArrayElementResist[E]);
            }

            for (int K = 0; K < AttackKindRateCount; ++K)
            {
                BW.Write(_ArrayAttackKindRate[K]);
            }

            BW.Write(_ListEffect.Count);
            foreach (MonsterEffect ActiveEffect in _ListEffect)
            {
                ActiveEffect.Save(BW);
            }

            BW.Write(_SoundBank);
            BW.Write(_ListSoundCue.Count);
            foreach (ActionSoundCue ActiveCue in _ListSoundCue)
            {
                ActiveCue.Save(BW);
            }

            BW.Write(_CannotBeLifted);

            for (int D = 0; D < DropItemCount; ++D)
            {
                BW.Write(_ArrayDropItem[D]);
            }

            BW.Write(_BadgeNumber);
            BW.Write(_GiftType);
            BW.Write(_ShadowModelName);

            BW.Write(_ListTextureGroup.Count);
            foreach (MonsterTextureGroup ActiveGroup in _ListTextureGroup)
            {
                ActiveGroup.Save(BW);
            }

            BW.Write(_Grade);
            BW.Write(_SwordEffectCount);
            BW.Write(_BookArea);
            BW.Write(_BookNumber);
            BW.Write(_ConditionResists);
            BW.Write(_LifeShareRate);
        }

        /// <summary>
        /// The motion an action script names (the first KEY line of that name), or -1.
        /// </summary>
        public int GetMotionIndex(string MotionName)
        {
            for (int M = 0; M < _ListMotionName.Count && M < _ListMotion.Count; ++M)
            {
                if (_ListMotionName[M] == MotionName)
                {
                    return M;
                }
            }

            return -1;
        }

        /// <summary>
        /// The hit of that name, or null.
        /// </summary>
        public ActionHit GetHit(string HitName)
        {
            foreach (ActionHit ActiveHit in _ListHit)
            {
                if (ActiveHit.Name == HitName)
                {
                    return ActiveHit;
                }
            }

            return null;
        }

        /// <summary>
        /// The effect of that name (SearchBaseNo), or null.
        /// </summary>
        public MonsterEffect GetEffect(string EffectName)
        {
            foreach (MonsterEffect ActiveEffect in _ListEffect)
            {
                if (ActiveEffect.Name == EffectName)
                {
                    return ActiveEffect;
                }
            }

            return null;
        }

        #region Properties

        [Category("General"),
        Description("Name shown by the lock-on cursor."),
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

        [Category("General"),
        Description("How the lock-on cursor and the treasure chests treat the monster."),
        DefaultValue(MonsterKinds.Normal)]
        public MonsterKinds Kind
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

        [Category("General"),
        Description("Family of the monster. Weapons with the matching anti-monster value deal it extra damage, and it drops the matching slayer."),
        DefaultValue(MonsterFamilies.Dinosaur)]
        public MonsterFamilies Family
        {
            get
            {
                return _Family;
            }
            set
            {
                _Family = value;
            }
        }

        [Category("General"),
        Description("Model of the monster, relative to Content/Bright Sky/Models, without the extension."),
        DefaultValue("")]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = value;
            }
        }

        [DisplayName("Shadow model"),
        Category("General"),
        Description("SHADOW_MODEL of the model's info.cfg: the model of its pack drawn as the monster's shadow volume (DrawShadowMonstor), "
            + "such as e01s.mds. Empty for none."),
        DefaultValue("")]
        public string ShadowModelName
        {
            get
            {
                return _ShadowModelName;
            }
            set
            {
                _ShadowModelName = value;
            }
        }

        [DisplayName("Texture animations"),
        Category("General"),
        Description("TEX_ANIME groups of the model's info.cfg: rectangles of the pack's pictures copied or scrolled onto the pictures the model "
            + "wears, each monster stepping its own groups once a tick while it is drawn. Scripts turn groups on and off (_SET_TEX_ANIME_SW).")]
        public List<MonsterTextureGroup> ListTextureGroup
        {
            get
            {
                return _ListTextureGroup;
            }
            set
            {
                _ListTextureGroup = value;
            }
        }

        [DisplayName("Attached Models"),
        Category("General"),
        Description("Up to three models the monster carries, each with the KEY lines of its own info.cfg. They stand and turn with the monster and"
            + " play the motion number it plays.")]
        public List<MonsterAttachment> ListAttachment
        {
            get
            {
                return _ListAttachment;
            }
            set
            {
                _ListAttachment = value;
            }
        }

        [Category("General"),
        Description("Behaviour script of the monster, relative to the game data, without the extension."),
        DefaultValue("")]
        public string ScriptPath
        {
            get
            {
                return _ScriptPath;
            }
            set
            {
                _ScriptPath = value;
            }
        }

        [Category("Stats"),
        Description("HP the monster has at full health."),
        DefaultValue(0)]
        public int MaximumHP
        {
            get
            {
                return _MaximumHP;
            }
            set
            {
                _MaximumHP = value;
            }
        }

        [Category("Stats"),
        Description("Amount taken off the damage of each hit."),
        DefaultValue(0)]
        public int Defense
        {
            get
            {
                return _Defense;
            }
            set
            {
                _Defense = value;
            }
        }

        [Category("Stats"),
        Description("Wear the monster puts on the WHP of the weapon that hits it."),
        DefaultValue(0)]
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

        [Category("Stats"),
        Description("Radius the monster keeps from other monsters."),
        DefaultValue(0f)]
        public float CollisionRadius
        {
            get
            {
                return _CollisionRadius;
            }
            set
            {
                _CollisionRadius = value;
            }
        }

        [Category("Stats"),
        Description("Height above the monster's feet where its cursor and its poison numbers go (BODY_SIZE in its info.cfg)."),
        DefaultValue(DefaultBodyHeight)]
        public float BodyHeight
        {
            get
            {
                return _BodyHeight;
            }
            set
            {
                _BodyHeight = value;
            }
        }

        [Category("Stats"),
        Description("Scale applied to the knockback of each hit."),
        DefaultValue(0f)]
        public float KnockbackScale
        {
            get
            {
                return _KnockbackScale;
            }
            set
            {
                _KnockbackScale = value;
            }
        }

        [Category("Stats"),
        Description("Percentage chance that a status ailment from a weapon takes hold."),
        DefaultValue(0)]
        public int StatusChance
        {
            get
            {
                return _StatusChance;
            }
            set
            {
                _StatusChance = value;
            }
        }

        [Category("Attributes"),
        Description("Percentage of fire attribute damage the monster takes. Also the weight of the Fire attachment when the monster drops one."),
        DefaultValue(0)]
        public int FireRate
        {
            get
            {
                return _FireRate;
            }
            set
            {
                _FireRate = value;
            }
        }

        [Category("Attributes"),
        Description("Percentage of ice attribute damage the monster takes. Also the weight of the Ice attachment when the monster drops one."),
        DefaultValue(0)]
        public int IceRate
        {
            get
            {
                return _IceRate;
            }
            set
            {
                _IceRate = value;
            }
        }

        [Category("Attributes"),
        Description("Percentage of thunder attribute damage the monster takes. Also the weight of the Thunder attachment when the monster drops one."),
        DefaultValue(0)]
        public int ThunderRate
        {
            get
            {
                return _ThunderRate;
            }
            set
            {
                _ThunderRate = value;
            }
        }

        [Category("Attributes"),
        Description("Percentage of wind attribute damage the monster takes. Also the weight of the Wind attachment when the monster drops one."),
        DefaultValue(0)]
        public int WindRate
        {
            get
            {
                return _WindRate;
            }
            set
            {
                _WindRate = value;
            }
        }

        [Category("Attributes"),
        Description("Percentage of holy attribute damage the monster takes. Also the weight of the Holy attachment when the monster drops one."),
        DefaultValue(0)]
        public int HolyRate
        {
            get
            {
                return _HolyRate;
            }
            set
            {
                _HolyRate = value;
            }
        }

        [Category("Damage Taken"),
        Description("Percentage of damage the monster takes from Toan, from the game's monster table. Each body sphere its script sets starts again at 100."),
        DefaultValue(0)]
        public int ToanDamageRate
        {
            get
            {
                return _ToanDamageRate;
            }
            set
            {
                _ToanDamageRate = value;
            }
        }

        [Category("Damage Taken"),
        Description("Percentage of damage the monster takes from Xiao, from the game's monster table. Each body sphere its script sets starts again at 100."),
        DefaultValue(0)]
        public int XiaoDamageRate
        {
            get
            {
                return _XiaoDamageRate;
            }
            set
            {
                _XiaoDamageRate = value;
            }
        }

        [Category("Damage Taken"),
        Description("Percentage of damage the monster takes from Goro, from the game's monster table. Each body sphere its script sets starts again at 100."),
        DefaultValue(0)]
        public int GoroDamageRate
        {
            get
            {
                return _GoroDamageRate;
            }
            set
            {
                _GoroDamageRate = value;
            }
        }

        [Category("Damage Taken"),
        Description("Percentage of damage the monster takes from Ruby, from the game's monster table. Each body sphere its script sets starts again at 100."),
        DefaultValue(0)]
        public int RubyDamageRate
        {
            get
            {
                return _RubyDamageRate;
            }
            set
            {
                _RubyDamageRate = value;
            }
        }

        [Category("Damage Taken"),
        Description("Percentage of damage the monster takes from Ungaga, from the game's monster table. Each body sphere its script sets starts again at 100."),
        DefaultValue(0)]
        public int UngagaDamageRate
        {
            get
            {
                return _UngagaDamageRate;
            }
            set
            {
                _UngagaDamageRate = value;
            }
        }

        [Category("Damage Taken"),
        Description("Percentage of damage the monster takes from Osmond, from the game's monster table. Each body sphere its script sets starts again at 100."),
        DefaultValue(0)]
        public int OsmondDamageRate
        {
            get
            {
                return _OsmondDamageRate;
            }
            set
            {
                _OsmondDamageRate = value;
            }
        }

        [Category("Damage Taken"),
        Description("Percentage of damage the monster takes from hits no character owns, such as thrown items."),
        DefaultValue(0)]
        public int ItemDamageRate
        {
            get
            {
                return _ItemDamageRate;
            }
            set
            {
                _ItemDamageRate = value;
            }
        }

        [Category("Rewards"),
        Description("ABS the weapon that defeats the monster gains."),
        DefaultValue(0)]
        public int Abs
        {
            get
            {
                return _Abs;
            }
            set
            {
                _Abs = value;
            }
        }

        [Category("Rewards"),
        Description("Least amount of money the monster drops."),
        DefaultValue(0)]
        public int Money
        {
            get
            {
                return _Money;
            }
            set
            {
                _Money = value;
            }
        }

        [Category("Rewards"),
        Description("Percentage chance that the monster drops money."),
        DefaultValue(0)]
        public int MoneyChance
        {
            get
            {
                return _MoneyChance;
            }
            set
            {
                _MoneyChance = value;
            }
        }

        [Category("Rewards"),
        Description("The monster can drop a key, an attachment or money."),
        DefaultValue(false)]
        public bool DropsItems
        {
            get
            {
                return _DropsItems;
            }
            set
            {
                _DropsItems = value;
            }
        }

        [Category("Rewards"),
        Description("Name of the item a Steal weapon can take from the monster. Empty for none."),
        DefaultValue("")]
        public string StealItem
        {
            get
            {
                return _StealItem;
            }
            set
            {
                _StealItem = value;
            }
        }

        [Category("Rewards"),
        Description("Name of the item the monster sometimes drops in place of a key. Empty for none."),
        DefaultValue("")]
        public string RareItem
        {
            get
            {
                return _RareItem;
            }
            set
            {
                _RareItem = value;
            }
        }

        [DisplayName("Motions"),
        Category("Behaviour"),
        Description("Key frames of each motion of the model, in the order of its animations. The monster's script plays them by index.")]
        public List<MonsterMotion> ListMotion
        {
            get
            {
                return _ListMotion;
            }
            set
            {
                _ListMotion = value;
            }
        }

        [DisplayName("Shots"),
        Category("Behaviour"),
        Description("Projectiles the monster's script fires: the first with _SET_SHOT, the second with _SET_SHOT2.")]
        public List<MonsterShot> ListShot
        {
            get
            {
                return _ListShot;
            }
            set
            {
                _ListShot = value;
            }
        }

        [Category("Action script"),
        Description("Number of the monster in Dark Cloud 2's monster table (base_monster_define): spawn tables (mos_place) name monsters by it."),
        DefaultValue(0)]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                _Number = value;
            }
        }

        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Content),
        DisplayName("Motion names"),
        Category("Action script"),
        Description("Name of each motion, in the order of Motions (the KEY lines' names): Dark Cloud 2 scripts start motions by these names.")]
        public List<string> ListMotionName
        {
            get
            {
                return _ListMotionName;
            }
            set
            {
                _ListMotionName = value;
            }
        }

        [DisplayName("Entry objects"),
        Category("Action script"),
        Description("Frames of the model named by OBJECT_NAME2 lines: where lock-on aims, the spheres attacks hit, the frames damage entries span.")]
        public List<ActionEntryObject> ListEntryObject
        {
            get
            {
                return _ListEntryObject;
            }
            set
            {
                _ListEntryObject = value;
            }
        }

        [DisplayName("Hits"),
        Category("Action script"),
        Description("The attacks the monster's script names (_SET_DMG2), as Damage_Param_Table gives them.")]
        public List<ActionHit> ListHit
        {
            get
            {
                return _ListHit;
            }
            set
            {
                _ListHit = value;
            }
        }

        [Category("Action script"),
        Description("Attack power: the damage of the monster's hits before the player's defence."),
        DefaultValue(0)]
        public int Attack
        {
            get
            {
                return _Attack;
            }
            set
            {
                _Attack = value;
            }
        }

        [Category("Action script"),
        Description("Width of the body (second value of BODY_SIZE): the monster moves against walls with this radius and keeps twice the sum "
            + "of both widths from other characters."),
        DefaultValue(0f)]
        public float BodyWidth
        {
            get
            {
                return _BodyWidth;
            }
            set
            {
                _BodyWidth = value;
            }
        }

        [Category("Action script"),
        Description("Chance out of 100 that the monster guards a hit."),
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

        [Category("Action script"),
        Description("Chance out of 100 that the monster dodges (program 800) an attack of the player locking it on."),
        DefaultValue(0)]
        public int EscapeRate
        {
            get
            {
                return _EscapeRate;
            }
            set
            {
                _EscapeRate = value;
            }
        }

        [Category("Action script"),
        Description("Chance out of 100 that the monster steps aside (program 900) from an attack of murderous mode 1."),
        DefaultValue(0)]
        public int MurderousEscapeRate
        {
            get
            {
                return _MurderousEscapeRate;
            }
            set
            {
                _MurderousEscapeRate = value;
            }
        }

        [Category("Action script"),
        Description("Stagger hits must build up to make the monster flinch; 0 to flinch at every hit."),
        DefaultValue(0)]
        public int StaggerLimit
        {
            get
            {
                return _StaggerLimit;
            }
            set
            {
                _StaggerLimit = value;
            }
        }

        [Category("Action script"),
        Description("Hits that fill the monster's rage (gekirin): once filled it attacks harder for 900 ticks."),
        DefaultValue(0)]
        public int RageHits
        {
            get
            {
                return _RageHits;
            }
            set
            {
                _RageHits = value;
            }
        }

        [Category("Action script"),
        Description("A boss has no rage."),
        DefaultValue(false)]
        public bool IsBoss
        {
            get
            {
                return _IsBoss;
            }
            set
            {
                _IsBoss = value;
            }
        }

        [Category("Action script"),
        Description("MONSTER_TBL_FLAG bits: 1 hits never make the monster flinch, 4 hits never knock it back."),
        DefaultValue(0)]
        public int ReactionFlags
        {
            get
            {
                return _ReactionFlags;
            }
            set
            {
                _ReactionFlags = value;
            }
        }

        [Category("Action script"),
        Description("Percentage of each of the 8 element values of a hit added to its damage.")]
        public int[] ArrayElementResist
        {
            get
            {
                return _ArrayElementResist;
            }
            set
            {
                _ArrayElementResist = value;
            }
        }

        [Category("Action script"),
        Description("Percentage of the damage of each group of attack kinds (ext_param): 0 Max's melee, 1 his gun, 4 Monica's melee, 10 monsters.")]
        public int[] ArrayAttackKindRate
        {
            get
            {
                return _ArrayAttackKindRate;
            }
            set
            {
                _ArrayAttackKindRate = value;
            }
        }

        [DisplayName("Effects"),
        Category("Action script"),
        Description("The effects the monster's script and its effects' scripts start by name, from the effect table (eff_spt_base_def).")]
        public List<MonsterEffect> ListEffect
        {
            get
            {
                return _ListEffect;
            }
            set
            {
                _ListEffect = value;
            }
        }

        [DisplayName("Sound bank"),
        Category("Action script"),
        Description("Dark Cloud 2's sound bank of the monster (snd2/mon/EN_nnn.snd, the table's sound_no), whose sounds are WAV files in Sounds/<bank>. Empty for none."),
        DefaultValue("")]
        public string SoundBank
        {
            get
            {
                return _SoundBank;
            }
            set
            {
                _SoundBank = value;
            }
        }

        [DisplayName("Sound cues"),
        Category("Action script"),
        Description("The sounds the monster's motions play at their key frames (SE and SELP lines of its pack's info.cfg).")]
        public List<ActionSoundCue> ListSoundCue
        {
            get
            {
                return _ListSoundCue;
            }
            set
            {
                _ListSoundCue = value;
            }
        }

        [DisplayName("Cannot be lifted"),
        Category("Action script"),
        Description("MONSTER_LIFT_FORBIDDEN: Monica's catch (_CHECK_CATCH) cannot lift the monster."),
        DefaultValue(false)]
        public bool CannotBeLifted
        {
            get
            {
                return _CannotBeLifted;
            }
            set
            {
                _CannotBeLifted = value;
            }
        }

        [DisplayName("Dropped items"),
        Category("Rewards"),
        Description("drop_item: the item numbers of the three drop slots, 0 for none. On death (_SET_DEAD_START) one roll in six drops the first, "
            + "or the second when the roll is under 20; one in four also drops the third.")]
        public int[] ArrayDropItem
        {
            get
            {
                return _ArrayDropItem;
            }
            set
            {
                _ArrayDropItem = value;
            }
        }

        [DisplayName("Badge"),
        Category("Rewards"),
        Description("user_mons_id: the monster transformation badge this monster leaves when a hit fit for it kills it while the party holds the "
            + "Badge Box (holy water for the 0xB0 to 0xB4 kinds, a badge drop weapon for 0xDC); -1 for none."),
        DefaultValue(-1)]
        public int BadgeNumber
        {
            get
            {
                return _BadgeNumber;
            }
            set
            {
                _BadgeNumber = value;
            }
        }

        [DisplayName("Gift type"),
        Category("Rewards"),
        Description("gift_type: the row of the game's gift table this monster answers to; a Gift Capsule holding three of that row's item, thrown "
            + "at it while the party holds the Badge Box, marks it to leave its badge. -1 for none."),
        DefaultValue(-1)]
        public int GiftType
        {
            get
            {
                return _GiftType;
            }
            set
            {
                _GiftType = value;
            }
        }

        [Category("Action script"),
        Description("The monster's grade (base_monster_define's second number), which action scripts read (_GET_MONS_GRADE) to pick their attacks."),
        DefaultValue(0)]
        public int Grade
        {
            get
            {
                return _Grade;
            }
            set
            {
                _Grade = value;
            }
        }

        [DisplayName("Weapon trails"),
        Category("Action script"),
        Description("sw_effect_num: how many weapon trails the monster may draw at once; its action script starts them on its motions (_SW_EFFECT)."),
        DefaultValue(0)]
        public int SwordEffectCount
        {
            get
            {
                return _SwordEffectCount;
            }
            set
            {
                _SwordEffectCount = value;
            }
        }

        [DisplayName("Area"),
        Category("Monster book"),
        Description("area_no: the dungeon the book of the monsters says it lives in, from 0; -1 for a monster without a page."),
        DefaultValue(NoBookPage)]
        public int BookArea
        {
            get
            {
                return _BookArea;
            }
            set
            {
                _BookArea = value;
            }
        }

        [DisplayName("Page"),
        Category("Monster book"),
        Description("memo_index: the monster's page in the book of the monsters, from 1; monsters of a same page share it. -1 for none."),
        DefaultValue(NoBookPage)]
        public int BookNumber
        {
            get
            {
                return _BookNumber;
            }
            set
            {
                _BookNumber = value;
            }
        }

        [DisplayName("Resists"),
        Category("Stats"),
        Description("resist_attr: the conditions of a Dark Cloud 2 hit (ActionHit.Status) that never take hold of the monster."),
        DefaultValue(0)]
        public int ConditionResists
        {
            get
            {
                return _ConditionResists;
            }
            set
            {
                _ConditionResists = value;
            }
        }

        [DisplayName("Life share %"),
        Category("Stats"),
        Description("ratio_damage_rate: how much of a hit that takes a share of the highest life the monster takes, in percent."),
        DefaultValue(DefaultLifeShareRate)]
        public int LifeShareRate
        {
            get
            {
                return _LifeShareRate;
            }
            set
            {
                _LifeShareRate = value;
            }
        }

        #endregion
    }
}
