using System;
using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A weapon one character can equip: its starting stats, attachment slots, attributes, special abilities and the weapons it builds up into.
    /// </summary>
    public class Weapon
    {

        public enum SlotKinds { None, Attachment, Synthesis }

        /// <summary>
        /// How a gun fires (BtActStatus.gun_type): MachineGun while held until the gauge runs out, Heavy one shot at a full gauge, Flame a
        /// flame while held. None for every weapon that is not a gun.
        /// </summary>
        public enum GunKinds { None, MachineGun, Heavy, Flame }

        /// <summary>
        /// How a laser gun's shot looks and flies (Dark Cloud 2's LASER_VISUAL_CODE): Green small, Blue faster, Purple large and speeding up.
        /// Cyan and Orange are the ridepod's.
        /// </summary>
        public enum LaserLooks { Green, Blue, Purple, Cyan, Orange }

        /// <summary>
        /// Which piece of the ridepod a weapon file of the ridepod is (RB_PARTS kind: 0 body, 1 arm, 2 legs, 3 energy pack). None for every
        /// other weapon.
        /// </summary>
        public enum RidepodParts { None, Body, Arm, Legs, Pack }

        [Flags]
        public enum WeaponAbilities
        {
            None = 0,
            BigBucks = 0x0002,
            Poor = 0x0004,
            Quench = 0x0008,
            Thirst = 0x0010,
            Poison = 0x0020,
            Stop = 0x0040,
            Steal = 0x0080,
            Fragile = 0x0100,
            Durable = 0x0200,
            Drain = 0x0400,
            Heal = 0x0800,
            Critical = 0x1000,
            AbsUp = 0x2000,
        }

        public const string ContentPath = "Content/Bright Sky/Weapons/";
        public const string FileExtension = ".bsw";
        public const int SlotCount = 6;

        /// <summary>
        /// The monsters to beat before a weapon of Dark Cloud 2 can be built up into this one.
        /// </summary>
        public const int BuildUpMonsterCount = 3;
        public const int NoBuildUpMonster = -1;

        public readonly string RelativePath;

        private string _Name;
        private string _Description;
        private int _Owner;
        private string _ModelPath;
        private int _WHP;
        private int _Attack;
        private int _Endurance;
        private int _Speed;
        private int _Magic;
        private int _AttackMaximum;
        private int _MagicMaximum;
        private SlotKinds[] ArraySlot;
        private WeaponAttributes _Attributes;
        private int _AbsBase;
        private int _AbsPerLevel;
        private WeaponAbilities _Abilities;
        private List<string> _ListBuildUpWeaponPath;
        private int _IconIndex;
        private GunKinds _GunKind;
        private int _ShotIndex;
        private int _ActionCode;
        private int _ShotType;
        private int _TrailPalette;
        private int[] _ArrayElement;
        private LaserLooks _LaserLook;
        private RidepodParts _RidepodPart;
        private int _PartOffset;
        private int _PartType;
        private int _Defense;
        private int _Energy;
        private List<string> _ListEffectName;
        private int _SynthPoints;
        private int _SynthPointsPerLevel;
        private int _BuyPrice;
        private int _SellPrice;
        private int _EnduranceMaximum;
        private int[] _ArrayElementMaximum;
        private int[] _ArrayBuildUpMonster;
        private int _CapacityUse;

        public Weapon()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _Description = string.Empty;
            _ModelPath = string.Empty;
            ArraySlot = new SlotKinds[SlotCount];
            _Attributes = new WeaponAttributes();
            _ListBuildUpWeaponPath = new List<string>();
            _IconIndex = -1;
            _GunKind = GunKinds.None;
            _ShotIndex = 0;
            _ActionCode = 0;
            _ShotType = 0;
            _TrailPalette = 0;
            _ArrayElement = new int[ActionHit.ElementCount];
            _ArrayElementMaximum = new int[ActionHit.ElementCount];
            _ArrayBuildUpMonster = new int[BuildUpMonsterCount];
            for (int M = 0; M < BuildUpMonsterCount; ++M)
            {
                _ArrayBuildUpMonster[M] = NoBuildUpMonster;
            }

            _LaserLook = LaserLooks.Green;
            _RidepodPart = RidepodParts.None;
            _PartOffset = 0;
            _PartType = 0;
            _Defense = 0;
            _Energy = 0;
            _CapacityUse = 0;
            _ListEffectName = new List<string>();
            _SynthPoints = 0;
            _SynthPointsPerLevel = 0;
            _BuyPrice = 0;
            _SellPrice = 0;
            _EnduranceMaximum = 0;
        }

        /// <summary>
        /// WeaponPath is relative to Content/Bright Sky/Weapons, without the extension.
        /// </summary>
        public Weapon(string WeaponPath)
            : this(ContentPath, WeaponPath)
        {
        }

        /// <summary>
        /// WeaponPath is relative to WeaponFolder, without the extension: Content/Bright Sky/Weapons/ for Dark Cloud's weapons,
        /// Content/Bright Sky 2/Weapons/ for Dark Cloud 2's.
        /// </summary>
        public Weapon(string WeaponFolder, string WeaponPath)
        {
            RelativePath = WeaponPath;

            FileStream FS = new FileStream(WeaponFolder + WeaponPath + FileExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            ArraySlot = new SlotKinds[SlotCount];
            _ListBuildUpWeaponPath = new List<string>();
            _ArrayElement = new int[ActionHit.ElementCount];
            _ArrayElementMaximum = new int[ActionHit.ElementCount];
            _ArrayBuildUpMonster = new int[BuildUpMonsterCount];
            Load(BR);

            BR.Close();
            FS.Close();
        }

        public Weapon(BinaryReader BR)
        {
            RelativePath = string.Empty;
            ArraySlot = new SlotKinds[SlotCount];
            _ListBuildUpWeaponPath = new List<string>();
            _ArrayElement = new int[ActionHit.ElementCount];
            _ArrayElementMaximum = new int[ActionHit.ElementCount];
            _ArrayBuildUpMonster = new int[BuildUpMonsterCount];
            Load(BR);
        }

        private void Load(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Owner = BR.ReadInt32();
            _ModelPath = BR.ReadString();

            _WHP = BR.ReadInt32();
            _Attack = BR.ReadInt32();
            _Endurance = BR.ReadInt32();
            _Speed = BR.ReadInt32();
            _Magic = BR.ReadInt32();
            _AttackMaximum = BR.ReadInt32();
            _MagicMaximum = BR.ReadInt32();

            for (int S = 0; S < SlotCount; ++S)
            {
                ArraySlot[S] = (SlotKinds)BR.ReadByte();
            }

            _Attributes = new WeaponAttributes(BR);
            _AbsBase = BR.ReadInt32();
            _AbsPerLevel = BR.ReadInt32();
            _Abilities = (WeaponAbilities)BR.ReadInt32();

            int ListBuildUpWeaponPathCount = BR.ReadInt32();
            for (int W = 0; W < ListBuildUpWeaponPathCount; ++W)
            {
                _ListBuildUpWeaponPath.Add(BR.ReadString());
            }

            _IconIndex = BR.ReadInt32();
            _GunKind = (GunKinds)BR.ReadByte();
            _ShotIndex = BR.ReadInt32();
            _ActionCode = BR.ReadInt32();
            _ShotType = BR.ReadInt32();
            _TrailPalette = BR.ReadInt32();

            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                _ArrayElement[E] = BR.ReadInt32();
            }

            _LaserLook = (LaserLooks)BR.ReadInt32();
            _RidepodPart = (RidepodParts)BR.ReadInt32();
            _PartOffset = BR.ReadInt32();
            _PartType = BR.ReadInt32();
            _Defense = BR.ReadInt32();
            _Energy = BR.ReadInt32();

            int ListEffectNameCount = BR.ReadInt32();
            _ListEffectName = new List<string>(ListEffectNameCount);
            for (int E = 0; E < ListEffectNameCount; ++E)
            {
                _ListEffectName.Add(BR.ReadString());
            }

            _SynthPoints = BR.ReadInt32();
            _SynthPointsPerLevel = BR.ReadInt32();
            _BuyPrice = BR.ReadInt32();
            _SellPrice = BR.ReadInt32();
            _EnduranceMaximum = BR.ReadInt32();
            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                _ArrayElementMaximum[E] = BR.ReadInt32();
            }

            for (int M = 0; M < BuildUpMonsterCount; ++M)
            {
                _ArrayBuildUpMonster[M] = BR.ReadInt32();
            }

            _CapacityUse = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write(_Owner);
            BW.Write(_ModelPath);

            BW.Write(_WHP);
            BW.Write(_Attack);
            BW.Write(_Endurance);
            BW.Write(_Speed);
            BW.Write(_Magic);
            BW.Write(_AttackMaximum);
            BW.Write(_MagicMaximum);

            for (int S = 0; S < SlotCount; ++S)
            {
                BW.Write((byte)ArraySlot[S]);
            }

            _Attributes.Save(BW);
            BW.Write(_AbsBase);
            BW.Write(_AbsPerLevel);
            BW.Write((int)_Abilities);

            BW.Write(_ListBuildUpWeaponPath.Count);
            foreach (string BuildUpWeaponPath in _ListBuildUpWeaponPath)
            {
                BW.Write(BuildUpWeaponPath);
            }

            BW.Write(_IconIndex);
            BW.Write((byte)_GunKind);
            BW.Write(_ShotIndex);
            BW.Write(_ActionCode);
            BW.Write(_ShotType);
            BW.Write(_TrailPalette);

            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                BW.Write(_ArrayElement[E]);
            }

            BW.Write((int)_LaserLook);
            BW.Write((int)_RidepodPart);
            BW.Write(_PartOffset);
            BW.Write(_PartType);
            BW.Write(_Defense);
            BW.Write(_Energy);

            BW.Write(_ListEffectName.Count);
            foreach (string EffectName in _ListEffectName)
            {
                BW.Write(EffectName);
            }

            BW.Write(_SynthPoints);
            BW.Write(_SynthPointsPerLevel);
            BW.Write(_BuyPrice);
            BW.Write(_SellPrice);
            BW.Write(_EnduranceMaximum);
            foreach (int ActiveMaximum in _ArrayElementMaximum)
            {
                BW.Write(ActiveMaximum);
            }

            foreach (int ActiveMonster in _ArrayBuildUpMonster)
            {
                BW.Write(ActiveMonster);
            }

            BW.Write(_CapacityUse);
        }

        public int GetAbsForNextLevel(int CurrentLevel)
        {
            int AbsNeeded = _AbsBase + _AbsPerLevel * CurrentLevel;

            if (AbsNeeded > 999)
            {
                return 999;
            }

            if (AbsNeeded <= 0)
            {
                return 99;
            }

            return AbsNeeded;
        }

        /// <summary>
        /// The kinds of the six sockets, None where the weapon has none.
        /// </summary>
        public SlotKinds[] GetSlots()
        {
            SlotKinds[] ArraySlotCopy = new SlotKinds[SlotCount];
            ArraySlot.CopyTo(ArraySlotCopy, 0);
            return ArraySlotCopy;
        }

        /// <summary>
        /// Every special ability of the weapon at once (WEAPON_DATA's option flags), which each owned copy starts with.
        /// </summary>
        public WeaponAbilities GetAbilities()
        {
            return _Abilities;
        }

        /// <summary>
        /// CheckWeaponOptionStatus: two opposite abilities on one weapon take each other away: Big Bucks and Poor, Quench and Thirst, Fragile and
        /// Durable, Drain and Heal.
        /// </summary>
        public static WeaponAbilities RemoveOpposites(WeaponAbilities Abilities)
        {
            WeaponAbilities[] ArrayPair = new WeaponAbilities[]
            {
                WeaponAbilities.BigBucks | WeaponAbilities.Poor,
                WeaponAbilities.Quench | WeaponAbilities.Thirst,
                WeaponAbilities.Fragile | WeaponAbilities.Durable,
                WeaponAbilities.Drain | WeaponAbilities.Heal,
            };

            foreach (WeaponAbilities ActivePair in ArrayPair)
            {
                if ((Abilities & ActivePair) == ActivePair)
                {
                    Abilities = Abilities & ~ActivePair;
                }
            }

            return Abilities;
        }

        private void SetAbility(WeaponAbilities Ability, bool HasAbility)
        {
            if (HasAbility)
            {
                _Abilities = _Abilities | Ability;
            }
            else
            {
                _Abilities = _Abilities & ~Ability;
            }
        }

        #region Properties

        [Category("General"),
        Description("Cell of the weapon and attachment icon sheet (32 by 32 cells, 8 per row), or -1 for none."),
        DefaultValue(-1)]
        public int IconIndex
        {
            get
            {
                return _IconIndex;
            }
            set
            {
                _IconIndex = value;
            }
        }

        [Category("General"),
        Description("Name shown in the menus."),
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
        Description("Text shown under the name in the menus."),
        DefaultValue("")]
        public string Description
        {
            get
            {
                return _Description;
            }
            set
            {
                _Description = value;
            }
        }

        [Category("General"),
        Description("Number of the character who can equip the weapon (PlayerCharacter.Number)."),
        DefaultValue(0)]
        public int Owner
        {
            get
            {
                return _Owner;
            }
            set
            {
                _Owner = value;
            }
        }

        [Category("General"),
        Description("Model of the weapon, relative to Content/Bright Sky/Models, without the extension."),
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

        [Category("Stats"),
        Description("Weapon hit points the weapon starts with. Hits wear them down and the weapon breaks at 0."),
        DefaultValue(0)]
        public int WHP
        {
            get
            {
                return _WHP;
            }
            set
            {
                _WHP = value;
            }
        }

        [Category("Stats"),
        Description("Attack the weapon starts with."),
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

        [Category("Stats"),
        Description("Endurance the weapon starts with. Higher endurance makes hits wear the WHP down more slowly."),
        DefaultValue(0)]
        public int Endurance
        {
            get
            {
                return _Endurance;
            }
            set
            {
                _Endurance = value;
            }
        }

        [Category("Stats"),
        Description("Speed the weapon starts with."),
        DefaultValue(0)]
        public int Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = value;
            }
        }

        [Category("Stats"),
        Description("Magic the weapon starts with. It strengthens the elemental attributes."),
        DefaultValue(0)]
        public int Magic
        {
            get
            {
                return _Magic;
            }
            set
            {
                _Magic = value;
            }
        }

        [Category("Stats"),
        Description("Highest attack the weapon can reach with level-ups and attachments."),
        DefaultValue(0)]
        public int AttackMaximum
        {
            get
            {
                return _AttackMaximum;
            }
            set
            {
                _AttackMaximum = value;
            }
        }

        [Category("Stats"),
        Description("Highest durability a Dark Cloud 2 weapon can reach (WEP_ST_L); 0 for no limit."),
        DefaultValue(0)]
        public int EnduranceMaximum
        {
            get
            {
                return _EnduranceMaximum;
            }
            set
            {
                _EnduranceMaximum = value;
            }
        }

        [Category("Stats"),
        Description("Highest values of Dark Cloud 2's 8 elements the weapon can reach (WEP_ST2_L).")]
        public int[] ArrayElementMaximum
        {
            get
            {
                return _ArrayElementMaximum;
            }
            set
            {
                _ArrayElementMaximum = value;
            }
        }

        [Category("Build Up"),
        Description("The numbers of the monsters to beat before another weapon can be built up into this one (WEP_BUILD of Dark Cloud 2), -1 for none.")]
        public int[] ArrayBuildUpMonster
        {
            get
            {
                return _ArrayBuildUpMonster;
            }
            set
            {
                _ArrayBuildUpMonster = value;
            }
        }

        [Category("Stats"),
        Description("Highest magic the weapon can reach with level-ups and attachments."),
        DefaultValue(0)]
        public int MagicMaximum
        {
            get
            {
                return _MagicMaximum;
            }
            set
            {
                _MagicMaximum = value;
            }
        }

        [Category("Slots"),
        Description("What attachment slot 1 accepts. Synthesis slots also accept synthesis spheres."),
        DefaultValue(SlotKinds.None)]
        public SlotKinds Slot1
        {
            get
            {
                return ArraySlot[0];
            }
            set
            {
                ArraySlot[0] = value;
            }
        }

        [Category("Slots"),
        Description("What attachment slot 2 accepts. Synthesis slots also accept synthesis spheres."),
        DefaultValue(SlotKinds.None)]
        public SlotKinds Slot2
        {
            get
            {
                return ArraySlot[1];
            }
            set
            {
                ArraySlot[1] = value;
            }
        }

        [Category("Slots"),
        Description("What attachment slot 3 accepts. Synthesis slots also accept synthesis spheres."),
        DefaultValue(SlotKinds.None)]
        public SlotKinds Slot3
        {
            get
            {
                return ArraySlot[2];
            }
            set
            {
                ArraySlot[2] = value;
            }
        }

        [Category("Slots"),
        Description("What attachment slot 4 accepts. Synthesis slots also accept synthesis spheres."),
        DefaultValue(SlotKinds.None)]
        public SlotKinds Slot4
        {
            get
            {
                return ArraySlot[3];
            }
            set
            {
                ArraySlot[3] = value;
            }
        }

        [Category("Slots"),
        Description("What attachment slot 5 accepts. Synthesis slots also accept synthesis spheres."),
        DefaultValue(SlotKinds.None)]
        public SlotKinds Slot5
        {
            get
            {
                return ArraySlot[4];
            }
            set
            {
                ArraySlot[4] = value;
            }
        }

        [Category("Slots"),
        Description("What attachment slot 6 accepts. Synthesis slots also accept synthesis spheres."),
        DefaultValue(SlotKinds.None)]
        public SlotKinds Slot6
        {
            get
            {
                return ArraySlot[5];
            }
            set
            {
                ArraySlot[5] = value;
            }
        }

        [Category("Attributes"),
        Description("Elemental attributes and anti-monster values the weapon starts with.")]
        public WeaponAttributes Attributes
        {
            get
            {
                return _Attributes;
            }
            set
            {
                _Attributes = value;
            }
        }

        [Category("Level"),
        Description("ABS needed to reach level 1. Each level after it adds ABS Per Level, up to 999."),
        DefaultValue(0)]
        public int AbsBase
        {
            get
            {
                return _AbsBase;
            }
            set
            {
                _AbsBase = value;
            }
        }

        [Category("Level"),
        Description("ABS added to the requirement of each level."),
        DefaultValue(0)]
        public int AbsPerLevel
        {
            get
            {
                return _AbsPerLevel;
            }
            set
            {
                _AbsPerLevel = value;
            }
        }

        [Category("Special Abilities"),
        Description("Defeated monsters drop twice as much money."),
        DefaultValue(false)]
        public bool BigBucks
        {
            get
            {
                return (_Abilities & WeaponAbilities.BigBucks) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.BigBucks, value);
            }
        }

        [Category("Special Abilities"),
        Description("Defeated monsters drop half as much money."),
        DefaultValue(false)]
        public bool Poor
        {
            get
            {
                return (_Abilities & WeaponAbilities.Poor) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Poor, value);
            }
        }

        [Category("Special Abilities"),
        Description("The wielder gets thirsty more slowly."),
        DefaultValue(false)]
        public bool Quench
        {
            get
            {
                return (_Abilities & WeaponAbilities.Quench) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Quench, value);
            }
        }

        [Category("Special Abilities"),
        Description("The wielder gets thirsty twice as fast."),
        DefaultValue(false)]
        public bool Thirst
        {
            get
            {
                return (_Abilities & WeaponAbilities.Thirst) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Thirst, value);
            }
        }

        [Category("Special Abilities"),
        Description("Hits can poison the monster."),
        DefaultValue(false)]
        public bool Poison
        {
            get
            {
                return (_Abilities & WeaponAbilities.Poison) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Poison, value);
            }
        }

        [Category("Special Abilities"),
        Description("Hits can stop the monster."),
        DefaultValue(false)]
        public bool Stop
        {
            get
            {
                return (_Abilities & WeaponAbilities.Stop) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Stop, value);
            }
        }

        [Category("Special Abilities"),
        Description("Hits can steal an item from the monster."),
        DefaultValue(false)]
        public bool Steal
        {
            get
            {
                return (_Abilities & WeaponAbilities.Steal) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Steal, value);
            }
        }

        [Category("Special Abilities"),
        Description("The weapon loses WHP twice as fast."),
        DefaultValue(false)]
        public bool Fragile
        {
            get
            {
                return (_Abilities & WeaponAbilities.Fragile) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Fragile, value);
            }
        }

        [Category("Special Abilities"),
        Description("The weapon loses WHP half as fast."),
        DefaultValue(false)]
        public bool Durable
        {
            get
            {
                return (_Abilities & WeaponAbilities.Durable) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Durable, value);
            }
        }

        [Category("Special Abilities"),
        Description("Hits heal the wielder by part of the damage dealt."),
        DefaultValue(false)]
        public bool Drain
        {
            get
            {
                return (_Abilities & WeaponAbilities.Drain) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Drain, value);
            }
        }

        [Category("Special Abilities"),
        Description("The wielder slowly recovers HP."),
        DefaultValue(false)]
        public bool Heal
        {
            get
            {
                return (_Abilities & WeaponAbilities.Heal) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Heal, value);
            }
        }

        [Category("Special Abilities"),
        Description("Hits can defeat the monster at once."),
        DefaultValue(false)]
        public bool Critical
        {
            get
            {
                return (_Abilities & WeaponAbilities.Critical) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.Critical, value);
            }
        }

        [Category("Special Abilities"),
        Description("Defeated monsters give more ABS."),
        DefaultValue(false)]
        public bool AbsUp
        {
            get
            {
                return (_Abilities & WeaponAbilities.AbsUp) != 0;
            }
            set
            {
                SetAbility(WeaponAbilities.AbsUp, value);
            }
        }

        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Content),
        DisplayName("Build Up Weapons"),
        Category("Build Up"),
        Description("Weapons this weapon can build up into once its stats reach theirs, relative to Content/Bright Sky/Weapons, without the extension.")]
        public List<string> ListBuildUpWeaponPath
        {
            get
            {
                return _ListBuildUpWeaponPath;
            }
            set
            {
                _ListBuildUpWeaponPath = value;
            }
        }

        [Category("Gun"),
        Description("How the weapon fires when it is a gun."),
        DefaultValue(GunKinds.None)]
        public GunKinds GunKind
        {
            get
            {
                return _GunKind;
            }
            set
            {
                _GunKind = value;
            }
        }

        [Category("Gun"),
        Description("Shot of the owner's character the gun fires, by its place in the character's shots."),
        DefaultValue(0)]
        public int ShotIndex
        {
            get
            {
                return _ShotIndex;
            }
            set
            {
                _ShotIndex = value;
            }
        }

        [Category("Action script"),
        Description("What an action script's _GET_ACTION_CODE reads for this weapon in the main hand (Dark Cloud 2's model_no of WEP_SPE): "
            + "Max's c01.stb picks its combo by it. Dark Cloud's weapons leave it at 0."),
        DefaultValue(0)]
        public int ActionCode
        {
            get
            {
                return _ActionCode;
            }
            set
            {
                _ActionCode = value;
            }
        }

        [Category("Action script"),
        Description("What an action script's _GET_SHOT_TYPE reads for this weapon in the second hand (Dark Cloud 2's attack_type of WEP_SPE): "
            + "0 and 11 shoot one bullet at a time, 10 is a grenade launcher, 20 a laser gun, 30 a machine gun."),
        DefaultValue(0)]
        public int ShotType
        {
            get
            {
                return _ShotType;
            }
            set
            {
                _ShotType = value;
            }
        }

        [Category("Action script"),
        Description("Palette of the weapon (Dark Cloud 2's WEP_SPE palette): the swing trail shows the 64 x 32 cell (palette % 2, palette / 2) "
            + "of the trail texture, as CActionChara::RunScript sets it."),
        DefaultValue(0)]
        public int TrailPalette
        {
            get
            {
                return _TrailPalette;
            }
            set
            {
                _TrailPalette = value;
            }
        }

        [Category("Action script"),
        Description("Dark Cloud 2's 8 element values of the weapon (WEP_ST2): its hits carry them (SetDamageParam) and a monster adds the "
            + "share of them its element resistances give to the damage.")]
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

        [Category("Action script"),
        Description("How the shot of a laser gun (shot type 20) looks and flies; Dark Cloud 2 picks it by the gun's item: the Question Shooter's "
            + "is blue, the Supernova's purple, the others' green."),
        DefaultValue(LaserLooks.Green)]
        public LaserLooks LaserLook
        {
            get
            {
                return _LaserLook;
            }
            set
            {
                _LaserLook = value;
            }
        }

        [DisplayName("Ridepod part"),
        Category("Ridepod"),
        Description("Which piece of the ridepod the file is (RB_PARTS kind): its arm is the weapon its hits and shots deal, its energy pack its "
            + "life, its body its defence and its legs its move type. None for every other weapon."),
        DefaultValue(RidepodParts.None)]
        public RidepodParts RidepodPart
        {
            get
            {
                return _RidepodPart;
            }
            set
            {
                _RidepodPart = value;
            }
        }

        [DisplayName("Part offset"),
        Category("Ridepod"),
        Description("RB_PARTS file number of the piece (GetOffsetNo): an arm hangs from the legs' \"body\" frame of its number and plays the sound "
            + "bank CH_0 (number + 39); a body places the arm on its \"arm\" frame of its number and seats the Max inside of its number."),
        DefaultValue(0)]
        public int PartOffset
        {
            get
            {
                return _PartOffset;
            }
            set
            {
                _PartOffset = value;
            }
        }

        [DisplayName("Part type"),
        Category("Ridepod"),
        Description("RB_PARTS type of the piece (GetRoboInfoType): an arm's attack type (0 punches, 10 cannon, 20 sword, 30 machine gun, "
            + "40 four lasers, 50 and 60 punches, 70 missiles, 80 drill, 90 beam), the legs' move type (1 walk, 2 treads, 3 wheels, 4 walk, "
            + "5 fast treads, 6 and 7 flight). 0 for the others."),
        DefaultValue(0)]
        public int PartType
        {
            get
            {
                return _PartType;
            }
            set
            {
                _PartType = value;
            }
        }

        [Category("Ridepod"),
        Description("Defence a ridepod body gives (RB_PARTS defence, GetDefenceVol). 0 for the others."),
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

        [Category("Ridepod"),
        Description("Energy a ridepod energy pack holds: the ridepod's life (CopyGameData sets robo hp.max to it). 0 for the others."),
        DefaultValue(0)]
        public int Energy
        {
            get
            {
                return _Energy;
            }
            set
            {
                _Energy = value;
            }
        }

        [Category("Ridepod"),
        Description("Capacity of the ridepod's core a fitted part takes (RB_PARTS capacity). 0 for the others."),
        DefaultValue(0)]
        public int CapacityUse
        {
            get
            {
                return _CapacityUse;
            }
            set
            {
                _CapacityUse = value;
            }
        }

        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Content),
        DisplayName("Weapon Effects"),
        Category("Dark Cloud 2"),
        Description("Special powers of the weapon, relative to the Weapon Effects folder of its game, without the extension.")]
        public List<string> ListEffectName
        {
            get
            {
                return _ListEffectName;
            }
            set
            {
                _ListEffectName = value;
            }
        }

        [Category("Dark Cloud 2"),
        Description("WEP_SPE initial_fusion_point: the synth points a new weapon of this kind has."),
        DefaultValue(0)]
        public int SynthPoints
        {
            get
            {
                return _SynthPoints;
            }
            set
            {
                _SynthPoints = value;
            }
        }

        [Category("Dark Cloud 2"),
        Description("WEP_SPE fusion_point: the synth points each level up adds (AddFusionPoint, at most 999)."),
        DefaultValue(0)]
        public int SynthPointsPerLevel
        {
            get
            {
                return _SynthPointsPerLevel;
            }
            set
            {
                _SynthPointsPerLevel = value;
            }
        }

        [Category("Shop"),
        Description("What a shop asks for it (PriceList's buy_price), in gilda; 0 for nothing."),
        DefaultValue(0)]
        public int BuyPrice
        {
            get
            {
                return _BuyPrice;
            }
            set
            {
                _BuyPrice = value;
            }
        }

        [Category("Shop"),
        Description("PriceList's sell_price, in gilda. A Dark Cloud shop pays for a weapon only its attachments' prices (WeaponCalMoney)."),
        DefaultValue(0)]
        public int SellPrice
        {
            get
            {
                return _SellPrice;
            }
            set
            {
                _SellPrice = value;
            }
        }

        #endregion
    }
}
