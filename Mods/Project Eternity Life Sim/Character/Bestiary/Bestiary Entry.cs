using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature as a bestiary prints it: final defenses, Perception, saves, skills and strikes instead of a class, gear and
    // proficiencies. The game loads it as a character that reads these numbers; its abilities are traits such as Goblin Scuttle.
    public sealed class BestiaryEntry
    {
        public const string FolderPath = "Content/Life Sim/Bestiary/";
        public const string Extension = ".pebe";

        public readonly string RelativePath;
        private string _Name;
        private string _Description;
        private int _Level;
        private CharacterAncestry.CharacterSizes _Size;
        private string _CreatureTrait;
        private string _ModelPath;
        private string _FactionId;
        private string _AIProfilePath;
        private int _Perception;
        private int _ArmorClass;
        private int _Fortitude;
        private int _Reflex;
        private int _Will;
        private int _HitPoints;
        private List<BestiaryWeakness> _ListWeakness;
        private List<BestiaryResistance> _ListResistance;
        private readonly List<string> ListImmunity;
        private int _SpeedFeet;
        private int _Strength;
        private int _Dexterity;
        private int _Constitution;
        private int _Intelligence;
        private int _Wisdom;
        private int _Charisma;
        private List<BestiarySkill> _ListSkill;
        private List<BestiaryStrike> _ListStrike;
        private readonly List<string> ListAbilityPath;

        public BestiaryEntry()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _Description = string.Empty;
            _Level = 0;
            _Size = CharacterAncestry.CharacterSizes.Medium;
            _CreatureTrait = string.Empty;
            _ModelPath = string.Empty;
            _FactionId = string.Empty;
            _AIProfilePath = string.Empty;
            _ArmorClass = 10;
            _HitPoints = 1;
            _SpeedFeet = 25;
            _ListSkill = new List<BestiarySkill>();
            _ListStrike = new List<BestiaryStrike>();
            ListAbilityPath = new List<string>();
            _ListWeakness = new List<BestiaryWeakness>();
            _ListResistance = new List<BestiaryResistance>();
            ListImmunity = new List<string>();
        }

        public BestiaryEntry(string EntryPath)
            : this()
        {
            RelativePath = EntryPath;
            using FileStream FS = new FileStream(FolderPath + EntryPath + Extension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Read(BR);
        }

        public void Read(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Level = BR.ReadInt32();
            _Size = Enum.GetValues<CharacterAncestry.CharacterSizes>()[BR.ReadByte()];
            _CreatureTrait = BR.ReadString();
            _ModelPath = BR.ReadString();
            _FactionId = BR.ReadString();
            _AIProfilePath = BR.ReadString();
            _Perception = BR.ReadInt32();
            _ArmorClass = BR.ReadInt32();
            _Fortitude = BR.ReadInt32();
            _Reflex = BR.ReadInt32();
            _Will = BR.ReadInt32();
            _HitPoints = BR.ReadInt32();
            int ImmunityCount = BR.ReadInt32();
            ListImmunity.Clear();
            for (int I = 0; I < ImmunityCount; I++)
            {
                ListImmunity.Add(BR.ReadString());
            }
            int WeaknessCount = BR.ReadInt32();
            _ListWeakness.Clear();
            for (int W = 0; W < WeaknessCount; W++)
            {
                _ListWeakness.Add(new BestiaryWeakness(BR));
            }
            int ResistanceCount = BR.ReadInt32();
            _ListResistance.Clear();
            for (int R = 0; R < ResistanceCount; R++)
            {
                _ListResistance.Add(new BestiaryResistance(BR));
            }
            _SpeedFeet = BR.ReadInt32();
            _Strength = BR.ReadInt32();
            _Dexterity = BR.ReadInt32();
            _Constitution = BR.ReadInt32();
            _Intelligence = BR.ReadInt32();
            _Wisdom = BR.ReadInt32();
            _Charisma = BR.ReadInt32();
            int SkillCount = BR.ReadInt32();
            _ListSkill.Clear();
            for (int S = 0; S < SkillCount; S++)
            {
                _ListSkill.Add(new BestiarySkill(BR));
            }
            int StrikeCount = BR.ReadInt32();
            _ListStrike.Clear();
            for (int S = 0; S < StrikeCount; S++)
            {
                _ListStrike.Add(new BestiaryStrike(BR));
            }
            int AbilityCount = BR.ReadInt32();
            ListAbilityPath.Clear();
            for (int A = 0; A < AbilityCount; A++)
            {
                ListAbilityPath.Add(BR.ReadString());
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write(_Level);
            BW.Write(Convert.ToByte(_Size));
            BW.Write(_CreatureTrait);
            BW.Write(_ModelPath);
            BW.Write(_FactionId);
            BW.Write(_AIProfilePath);
            BW.Write(_Perception);
            BW.Write(_ArmorClass);
            BW.Write(_Fortitude);
            BW.Write(_Reflex);
            BW.Write(_Will);
            BW.Write(_HitPoints);
            BW.Write(ListImmunity.Count);
            foreach (string ImmunityName in ListImmunity)
            {
                BW.Write(ImmunityName);
            }
            BW.Write(_ListWeakness.Count);
            foreach (BestiaryWeakness SavedWeakness in _ListWeakness)
            {
                SavedWeakness.Write(BW);
            }
            BW.Write(_ListResistance.Count);
            foreach (BestiaryResistance SavedResistance in _ListResistance)
            {
                SavedResistance.Write(BW);
            }
            BW.Write(_SpeedFeet);
            BW.Write(_Strength);
            BW.Write(_Dexterity);
            BW.Write(_Constitution);
            BW.Write(_Intelligence);
            BW.Write(_Wisdom);
            BW.Write(_Charisma);
            BW.Write(_ListSkill.Count);
            foreach (BestiarySkill SavedSkill in _ListSkill)
            {
                SavedSkill.Write(BW);
            }
            BW.Write(_ListStrike.Count);
            foreach (BestiaryStrike SavedStrike in _ListStrike)
            {
                SavedStrike.Write(BW);
            }
            BW.Write(ListAbilityPath.Count);
            foreach (string AbilityPath in ListAbilityPath)
            {
                BW.Write(AbilityPath);
            }
        }

        // The strike the creature has ready besides its first one: the next on its sheet, or for one that fights from afar, one that is shot or thrown when neither of the
        // first two is. Null for none.
        public BestiaryStrike GetSecondStrike(bool FightsFromAfar)
        {
            if (_ListStrike.Count < 2)
            {
                return null;
            }

            if (FightsFromAfar && !_ListStrike[0].Ranged)
            {
                foreach (BestiaryStrike KnownStrike in _ListStrike)
                {
                    if (KnownStrike.Ranged)
                    {
                        return KnownStrike;
                    }
                }
            }

            return _ListStrike[1];
        }

        public List<string> GetAbilityPaths()
        {
            return ListAbilityPath;
        }

        public List<string> GetImmunities()
        {
            return ListImmunity;
        }

        #region Properties

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The creature's name, shown over it and in the encounter."),
        DefaultValueAttribute("")]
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

        [CategoryAttribute("Creature"),
        DescriptionAttribute("A short description of the creature."),
        DefaultValueAttribute("")]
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

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The creature's level."),
        DefaultValueAttribute(0)]
        public int Level
        {
            get
            {
                return _Level;
            }
            set
            {
                _Level = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The creature's size."),
        DefaultValueAttribute(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes Size
        {
            get
            {
                return _Size;
            }
            set
            {
                _Size = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The creature type that type-based effects check, such as Humanoid, Animal or Fey."),
        DefaultValueAttribute("")]
        public string CreatureTrait
        {
            get
            {
                return _CreatureTrait;
            }
            set
            {
                _CreatureTrait = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The 3D model, as a path under Content/Life Sim/Characters/Models."),
        DefaultValueAttribute("")]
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

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The combat faction from Combat Relations. Empty uses the Monster side."),
        DefaultValueAttribute("")]
        public string FactionId
        {
            get
            {
                return _FactionId;
            }
            set
            {
                _FactionId = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("How the creature thinks: an AI profile of Content/Life Sim/AI Profiles. Empty uses Default."),
        DefaultValueAttribute(""),
        TypeConverterAttribute(typeof(AIProfileNameConverter))]
        public string AIProfilePath
        {
            get
            {
                return _AIProfilePath;
            }
            set
            {
                _AIProfilePath = value;
            }
        }

        [CategoryAttribute("Senses"),
        DescriptionAttribute("The printed Perception modifier, also used for initiative."),
        DefaultValueAttribute(0)]
        public int Perception
        {
            get
            {
                return _Perception;
            }
            set
            {
                _Perception = value;
            }
        }

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("The printed Armor Class."),
        DefaultValueAttribute(10)]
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

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("The printed Fortitude save modifier."),
        DefaultValueAttribute(0)]
        public int Fortitude
        {
            get
            {
                return _Fortitude;
            }
            set
            {
                _Fortitude = value;
            }
        }

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("The printed Reflex save modifier."),
        DefaultValueAttribute(0)]
        public int Reflex
        {
            get
            {
                return _Reflex;
            }
            set
            {
                _Reflex = value;
            }
        }

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("The printed Will save modifier."),
        DefaultValueAttribute(0)]
        public int Will
        {
            get
            {
                return _Will;
            }
            set
            {
                _Will = value;
            }
        }

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("The printed Hit Points."),
        DefaultValueAttribute(1)]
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

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("What the creature is immune to, separated by commas: types of damage such as Poison, conditions such as Paralyzed, traits of effects such as Fear, Precision, Critical Hits, Nonlethal Attacks or Area Damage."),
        DefaultValueAttribute("")]
        public string Immunities
        {
            get
            {
                return string.Join(", ", ListImmunity);
            }
            set
            {
                ListImmunity.Clear();
                foreach (string ImmunityName in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    ListImmunity.Add(ImmunityName);
                }
            }
        }

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("What the creature takes more damage from. Each weakness counts once for a hit.")]
        public List<BestiaryWeakness> ListWeakness
        {
            get
            {
                return _ListWeakness;
            }
            set
            {
                _ListWeakness = value;
            }
        }

        [CategoryAttribute("Defenses"),
        DescriptionAttribute("What the creature takes less damage from.")]
        public List<BestiaryResistance> ListResistance
        {
            get
            {
                return _ListResistance;
            }
            set
            {
                _ListResistance = value;
            }
        }

        [CategoryAttribute("Movement"),
        DescriptionAttribute("The land Speed in feet."),
        DefaultValueAttribute(25)]
        public int SpeedFeet
        {
            get
            {
                return _SpeedFeet;
            }
            set
            {
                _SpeedFeet = value;
            }
        }

        [CategoryAttribute("Attributes"),
        DescriptionAttribute("The Strength modifier, for checks that read it."),
        DefaultValueAttribute(0)]
        public int Strength
        {
            get
            {
                return _Strength;
            }
            set
            {
                _Strength = value;
            }
        }

        [CategoryAttribute("Attributes"),
        DescriptionAttribute("The Dexterity modifier, for checks that read it."),
        DefaultValueAttribute(0)]
        public int Dexterity
        {
            get
            {
                return _Dexterity;
            }
            set
            {
                _Dexterity = value;
            }
        }

        [CategoryAttribute("Attributes"),
        DescriptionAttribute("The Constitution modifier, for checks that read it."),
        DefaultValueAttribute(0)]
        public int Constitution
        {
            get
            {
                return _Constitution;
            }
            set
            {
                _Constitution = value;
            }
        }

        [CategoryAttribute("Attributes"),
        DescriptionAttribute("The Intelligence modifier, for checks that read it."),
        DefaultValueAttribute(0)]
        public int Intelligence
        {
            get
            {
                return _Intelligence;
            }
            set
            {
                _Intelligence = value;
            }
        }

        [CategoryAttribute("Attributes"),
        DescriptionAttribute("The Wisdom modifier, for checks that read it."),
        DefaultValueAttribute(0)]
        public int Wisdom
        {
            get
            {
                return _Wisdom;
            }
            set
            {
                _Wisdom = value;
            }
        }

        [CategoryAttribute("Attributes"),
        DescriptionAttribute("The Charisma modifier, for checks that read it."),
        DefaultValueAttribute(0)]
        public int Charisma
        {
            get
            {
                return _Charisma;
            }
            set
            {
                _Charisma = value;
            }
        }

        [CategoryAttribute("Skills"),
        DescriptionAttribute("The skills the stat block prints, which the creature is trained in, such as Stealth +8. With any other skill, only its attribute counts.")]
        public List<BestiarySkill> ListSkill
        {
            get
            {
                return _ListSkill;
            }
            set
            {
                _ListSkill = value;
            }
        }

        [CategoryAttribute("Strikes"),
        DescriptionAttribute("The strikes as the stat block prints them. The creature holds the first two as its weapons.")]
        public List<BestiaryStrike> ListStrike
        {
            get
            {
                return _ListStrike;
            }
            set
            {
                _ListStrike = value;
            }
        }

        [CategoryAttribute("Abilities"),
        DescriptionAttribute("The creature's abilities as trait paths under Content/Life Sim/Traits, separated by commas, such as Goblin Scuttle."),
        DefaultValueAttribute("")]
        public string Abilities
        {
            get
            {
                return string.Join(", ", ListAbilityPath);
            }
            set
            {
                ListAbilityPath.Clear();
                foreach (string AbilityPath in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    ListAbilityPath.Add(AbilityPath);
                }
            }
        }

        #endregion
    }
}
