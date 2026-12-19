using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An affliction as the content describes it, such as a poison, a disease or a curse: the save against it, its stages, each with what a creature takes as it reaches the
    // stage and the conditions it has while it stays there, its onset and its maximum duration. A spell or an effect afflicts a creature with it at a stage, against a DC.
    public class Affliction
    {
        public enum TimeUnits : byte { Rounds, Minutes, Hours, Days, Weeks }

        // A round lasts 6 seconds of the world.
        private const double HoursPerRound = 6d / 3600d;

        private string _Name;
        private string _Description;
        private string _Save;
        private int _Level;
        private bool _Virulent;
        private bool _StacksOnExposure;
        private bool _Incapacitation;
        private string _ImmunityType;
        private string _ImmuneTraitPaths;
        private int _OnsetValue;
        private TimeUnits _OnsetUnit;
        private int _MaximumDurationValue;
        private TimeUnits _MaximumDurationUnit;
        private readonly List<AfflictionStage> _ListStage;
        // The path the affliction is read from, under Content/Life Sim/Afflictions, which a character's save names it by. Empty for one made in the editor.
        public readonly string RelativePath;

        public Affliction()
        {
            _Name = string.Empty;
            _Description = string.Empty;
            _Save = "Fortitude";
            _ImmunityType = string.Empty;
            _ImmuneTraitPaths = string.Empty;
            _ListStage = new List<AfflictionStage>();
            RelativePath = string.Empty;
        }

        public Affliction(string AfflictionPath)
            : this()
        {
            RelativePath = AfflictionPath;
            FileStream FS = new FileStream("Content/Life Sim/Afflictions/" + AfflictionPath + ".peaf", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Save = BR.ReadString();
            _Level = BR.ReadInt32();
            _Virulent = BR.ReadBoolean();
            _StacksOnExposure = BR.ReadBoolean();
            _Incapacitation = BR.ReadBoolean();
            _ImmunityType = BR.ReadString();
            _ImmuneTraitPaths = BR.ReadString();
            _OnsetValue = BR.ReadInt32();
            _OnsetUnit = (TimeUnits)BR.ReadByte();
            _MaximumDurationValue = BR.ReadInt32();
            _MaximumDurationUnit = (TimeUnits)BR.ReadByte();
            byte StageCount = BR.ReadByte();
            for (int S = 0; S < StageCount; ++S)
            {
                _ListStage.Add(new AfflictionStage(BR));
            }

            BR.Close();
            FS.Close();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write(_Save);
            BW.Write(_Level);
            BW.Write(_Virulent);
            BW.Write(_StacksOnExposure);
            BW.Write(_Incapacitation);
            BW.Write(_ImmunityType);
            BW.Write(_ImmuneTraitPaths);
            BW.Write(_OnsetValue);
            BW.Write((byte)_OnsetUnit);
            BW.Write(_MaximumDurationValue);
            BW.Write((byte)_MaximumDurationUnit);
            BW.Write((byte)_ListStage.Count);
            foreach (AfflictionStage SavedStage in _ListStage)
            {
                SavedStage.Write(BW);
            }
        }

        // How many hours of the world a duration lasts.
        public static double GetHours(int Value, TimeUnits Unit)
        {
            switch (Unit)
            {
                case TimeUnits.Rounds:
                    return Value * HoursPerRound;

                case TimeUnits.Minutes:
                    return Value / 60d;

                case TimeUnits.Hours:
                    return Value;

                case TimeUnits.Days:
                    return Value * 24d;

                default:
                    return Value * 24d * 7d;
            }
        }

        // A creature immune to its damage type, such as poison, or with one of its immune traits, such as goblins to goblin pox, is not afflicted.
        public bool IsImmune(PlayerCharacter Creature)
        {
            if (_ImmunityType.Length > 0 && Creature.Combat.IsImmune(_ImmunityType))
            {
                return true;
            }

            foreach (string TraitPath in _ImmuneTraitPaths.Split('|'))
            {
                if (TraitPath.Length > 0 && Creature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        #region Properties

        [Category("Affliction")]
        [Description("The name of the affliction, as the log shows it.")]
        [DefaultValue("")]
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

        [Category("Affliction")]
        [Description("What the affliction is.")]
        [DefaultValue("")]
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

        [Category("Affliction")]
        [Description("The save against the affliction: Fortitude, Reflex or Will.")]
        [DefaultValue("Fortitude")]
        public string Save
        {
            get
            {
                return _Save;
            }
            set
            {
                _Save = value;
            }
        }

        [Category("Affliction")]
        [Description("The level of the affliction.")]
        [DefaultValue(0)]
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

        [Category("Rules")]
        [Description("True for a virulent affliction: two successful saves in a row lower the stage by 1, and a critical success lowers it by 1 only.")]
        [DefaultValue(false)]
        public bool Virulent
        {
            get
            {
                return _Virulent;
            }
            set
            {
                _Virulent = value;
            }
        }

        [Category("Rules")]
        [Description("True when a new exposure raises the stage of a creature already afflicted, as a poison: by 1 on a failure, 2 on a critical failure. Otherwise it does nothing, as a disease.")]
        [DefaultValue(false)]
        public bool StacksOnExposure
        {
            get
            {
                return _StacksOnExposure;
            }
            set
            {
                _StacksOnExposure = value;
            }
        }

        [Category("Rules")]
        [Description("True when the saves against the affliction have the incapacitation trait, compared with the rank of the spell that gave it.")]
        [DefaultValue(false)]
        public bool Incapacitation
        {
            get
            {
                return _Incapacitation;
            }
            set
            {
                _Incapacitation = value;
            }
        }

        [Category("Rules")]
        [Description("The immunity that keeps a creature from the affliction, such as Poison or Disease. Empty for none.")]
        [DefaultValue("")]
        public string ImmunityType
        {
            get
            {
                return _ImmunityType;
            }
            set
            {
                _ImmunityType = value;
            }
        }

        [Category("Rules")]
        [Description("The creature traits whose creatures are immune, as TraitPath|TraitPath. Empty for none.")]
        [DefaultValue("")]
        public string ImmuneTraitPaths
        {
            get
            {
                return _ImmuneTraitPaths;
            }
            set
            {
                _ImmuneTraitPaths = value;
            }
        }

        [Category("Duration")]
        [Description("How long the affliction waits before its first stage, in OnsetUnit. 0 for no onset.")]
        [DefaultValue(0)]
        public int OnsetValue
        {
            get
            {
                return _OnsetValue;
            }
            set
            {
                _OnsetValue = value;
            }
        }

        [Category("Duration")]
        [Description("The unit of the onset.")]
        [DefaultValue(TimeUnits.Rounds)]
        public TimeUnits OnsetUnit
        {
            get
            {
                return _OnsetUnit;
            }
            set
            {
                _OnsetUnit = value;
            }
        }

        [Category("Duration")]
        [Description("How long the affliction lasts at most, in MaximumDurationUnit. 0 for no maximum.")]
        [DefaultValue(0)]
        public int MaximumDurationValue
        {
            get
            {
                return _MaximumDurationValue;
            }
            set
            {
                _MaximumDurationValue = value;
            }
        }

        [Category("Duration")]
        [Description("The unit of the maximum duration.")]
        [DefaultValue(TimeUnits.Rounds)]
        public TimeUnits MaximumDurationUnit
        {
            get
            {
                return _MaximumDurationUnit;
            }
            set
            {
                _MaximumDurationUnit = value;
            }
        }

        [Category("Stages")]
        [Description("The stages, from the first: each lists what a creature takes as it reaches the stage and how long the stage lasts before the next save.")]
        public List<AfflictionStage> Stages
        {
            get
            {
                return _ListStage;
            }
        }

        #endregion
    }
}
