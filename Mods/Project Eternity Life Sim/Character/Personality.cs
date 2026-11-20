using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum CombatTaste { Close, Snipe, Hide, BehindTheirLines, }

    public enum RouteStyle { Direct, Covered, Flank, }

    public class PersonalityWeight
    {
        private string _BehaviorName;
        private int _Delta;

        #region Properties

        [Category("Behavior Weights")]
        public string BehaviorName
        {
            get
            {
                return _BehaviorName;
            }
        
            set
            {
                _BehaviorName = value;
            }
        }

        [Category("Behavior Weights")]
        public int Delta
        {
            get
            {
                return _Delta;
            }
        
            set
            {
                _Delta = value;
            }
        }

        #endregion
    }

    public class Personality
    {
        private float _RoadPreference;
        private float _NeedRate = 1f;
        private float _HungerRate = 1f;
        private float _HygieneRate = 1f;
        private float _SleepRate = 1f;
        private float _SocialRate = 1f;
        private float _ComfortRate = 1f;
        private float _FunRate = 1f;
        private float _BladderRate = 1f;
        private int _HungerThresholdAdjustment;
        private int _SocialThresholdAdjustment;
        private int _ComfortThresholdAdjustment;
        private int _FunThresholdAdjustment;
        private int _SleepThresholdAdjustment;
        private int _HygieneThresholdAdjustment;
        private int _BladderThresholdAdjustment;
        private float _HappinessSocialWeight = 1f;
        public string Name { get; set; }
        public string Description { get; set; }
        public List<string> ListForbiddenBehaviorNames { get; set; }
        public List<string> ListGrantedBehaviorNames { get; set; }
        public List<PersonalityWeight> ListWeightDelta { get; set; }
        public bool WaiveRealTimeBudget { get; set; }
        public bool PrefersRun { get; set; }
        public bool PrefersOptionalLinks { get; set; }
        public bool HasCombatTaste { get; set; }
        public CombatTaste Taste { get; set; }
        public int DurationAdjustSeconds { get; set; }

        public Personality()
        {
            Name = string.Empty;
            Description = string.Empty;
            ListForbiddenBehaviorNames = new List<string>();
            ListGrantedBehaviorNames = new List<string>();
            ListWeightDelta = new List<PersonalityWeight>();
        }

        public Personality(BinaryReader BR)
            : this()
        {
            ReadConfiguration(BR);
        }

        public Personality Copy()
        {
            Personality Clone = new Personality();
            Clone.Name = Name;
            Clone.Description = Description;
            Clone.ListForbiddenBehaviorNames.AddRange(ListForbiddenBehaviorNames);
            Clone.ListGrantedBehaviorNames.AddRange(ListGrantedBehaviorNames);
            foreach (PersonalityWeight ActiveWeight in ListWeightDelta)
            {
                Clone.ListWeightDelta.Add(new PersonalityWeight
                {
                    BehaviorName = ActiveWeight.BehaviorName,
                    Delta = ActiveWeight.Delta,
                });
            }

            Clone.WaiveRealTimeBudget = WaiveRealTimeBudget;
            Clone.PrefersRun = PrefersRun;
            Clone.PrefersOptionalLinks = PrefersOptionalLinks;
            Clone.RoadPreference = RoadPreference;
            Clone.HasCombatTaste = HasCombatTaste;
            Clone.Taste = Taste;
            Clone.DurationAdjustSeconds = DurationAdjustSeconds;
            Clone.NeedRate = NeedRate;
            Clone.HungerRate = HungerRate;
            Clone.HygieneRate = HygieneRate;
            Clone.SleepRate = SleepRate;
            Clone.SocialRate = SocialRate;
            Clone.ComfortRate = ComfortRate;
            Clone.FunRate = FunRate;
            Clone.BladderRate = BladderRate;
            Clone.HungerThresholdAdjustment = HungerThresholdAdjustment;
            Clone.SocialThresholdAdjustment = SocialThresholdAdjustment;
            Clone.ComfortThresholdAdjustment = ComfortThresholdAdjustment;
            Clone.FunThresholdAdjustment = FunThresholdAdjustment;
            Clone.SleepThresholdAdjustment = SleepThresholdAdjustment;
            Clone.HygieneThresholdAdjustment = HygieneThresholdAdjustment;
            Clone.BladderThresholdAdjustment = BladderThresholdAdjustment;
            Clone.HappinessSocialWeight = HappinessSocialWeight;
            return Clone;
        }

        public void WriteConfiguration(BinaryWriter BW)
        {
            if (BW == null)
            {
                throw new ArgumentNullException(nameof(BW));
            }

            ValidateNeedRates();
            ValidateRoadPreference();
            string Name2 = Name;

            string NameOrDefault;

            if (Name2 != null)
            {
                NameOrDefault = Name2;
            }
            else
            {
                NameOrDefault = string.Empty;
            }

            BW.Write(NameOrDefault);
            string Description2 = Description;

            string DescriptionOrDefault;

            if (Description2 != null)
            {
                DescriptionOrDefault = Description2;
            }
            else
            {
                DescriptionOrDefault = string.Empty;
            }

            BW.Write(DescriptionOrDefault);
            WriteNames(BW, ListForbiddenBehaviorNames, nameof(ListForbiddenBehaviorNames));
            WriteNames(BW, ListGrantedBehaviorNames, nameof(ListGrantedBehaviorNames));
            if (ListWeightDelta == null || ListWeightDelta.Count > byte.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(ListWeightDelta), "A personality can contain at most 255 behavior weight adjustments.");
            }

            BW.Write((byte)ListWeightDelta.Count);
            foreach (PersonalityWeight ActiveWeight in ListWeightDelta)
            {
                string BehaviorName2 = ActiveWeight.BehaviorName;

                string BehaviorNameOrDefault;

                if (BehaviorName2 != null)
                {
                    BehaviorNameOrDefault = BehaviorName2;
                }
                else
                {
                    BehaviorNameOrDefault = string.Empty;
                }

                BW.Write(BehaviorNameOrDefault);
                BW.Write(ActiveWeight.Delta);
            }

            BW.Write(WaiveRealTimeBudget);
            BW.Write(PrefersRun);
            BW.Write(PrefersOptionalLinks);
            BW.Write(HasCombatTaste);
            BW.Write((int)Taste);
            BW.Write(DurationAdjustSeconds);
            BW.Write(NeedRate);
            BW.Write(SleepThresholdAdjustment);
            BW.Write(HygieneThresholdAdjustment);
            if (float.IsNaN(HappinessSocialWeight) || float.IsInfinity(HappinessSocialWeight) || HappinessSocialWeight < 0f)
            {
                throw new InvalidDataException("Personality Social happiness weight must be finite and non-negative.");
            }

            BW.Write(HappinessSocialWeight);
            BW.Write(HungerRate);
            BW.Write(HygieneRate);
            BW.Write(SleepRate);
            BW.Write(SocialRate);
            BW.Write(ComfortRate);
            BW.Write(FunRate);
            BW.Write(HungerThresholdAdjustment);
            BW.Write(SocialThresholdAdjustment);
            BW.Write(ComfortThresholdAdjustment);
            BW.Write(FunThresholdAdjustment);
            BW.Write(BladderRate);
            BW.Write(BladderThresholdAdjustment);
            BW.Write(RoadPreference);
        }

        void ReadConfiguration(BinaryReader BR)
        {
            Name = BR.ReadString();
            Description = BR.ReadString();
            ListForbiddenBehaviorNames = ReadNames(BR);
            ListGrantedBehaviorNames = ReadNames(BR);

            byte WeightCount = BR.ReadByte();
            ListWeightDelta = new List<PersonalityWeight>(WeightCount);
            for (int I = 0; I < WeightCount; ++I)
            {
                ListWeightDelta.Add(new PersonalityWeight
                {
                    BehaviorName = BR.ReadString(),
                    Delta = BR.ReadInt32(),
                });
            }

            WaiveRealTimeBudget = BR.ReadBoolean();
            PrefersRun = BR.ReadBoolean();
            PrefersOptionalLinks = BR.ReadBoolean();
            HasCombatTaste = BR.ReadBoolean();
            int TasteValue = BR.ReadInt32();
            if (!Enum.IsDefined(typeof(CombatTaste), TasteValue))
            {
                throw new InvalidDataException("Invalid personality combat taste: " + TasteValue);
            }

            Taste = (CombatTaste)TasteValue;
            DurationAdjustSeconds = BR.ReadInt32();
            NeedRate = BR.ReadSingle();
            SleepThresholdAdjustment = BR.ReadInt32();
            HygieneThresholdAdjustment = BR.ReadInt32();
            HappinessSocialWeight = BR.ReadSingle();
            if (float.IsNaN(HappinessSocialWeight) || float.IsInfinity(HappinessSocialWeight) || HappinessSocialWeight < 0f)
            {
                throw new InvalidDataException("Personality Social happiness weight must be finite and non-negative.");
            }

            HungerRate = BR.ReadSingle();
            HygieneRate = BR.ReadSingle();
            SleepRate = BR.ReadSingle();
            SocialRate = BR.ReadSingle();
            ComfortRate = BR.ReadSingle();
            FunRate = BR.ReadSingle();
            HungerThresholdAdjustment = BR.ReadInt32();
            SocialThresholdAdjustment = BR.ReadInt32();
            ComfortThresholdAdjustment = BR.ReadInt32();
            FunThresholdAdjustment = BR.ReadInt32();
            BladderRate = BR.ReadSingle();
            BladderThresholdAdjustment = BR.ReadInt32();
            RoadPreference = BR.ReadSingle();
            ValidateRoadPreference();
            ValidateNeedRates();
        }

        internal void ValidateRoadPreference()
        {
            if (float.IsNaN(RoadPreference) || float.IsInfinity(RoadPreference) || RoadPreference < -1f || RoadPreference > 1f)
            {
                throw new InvalidDataException("Personality RoadPreference must be finite and between -1 and 1.");
            }
        }

        internal void ValidateNeedRates()
        {
            ValidateNeedRate(NeedRate, nameof(NeedRate));
            ValidateNeedRate(HungerRate, nameof(HungerRate));
            ValidateNeedRate(HygieneRate, nameof(HygieneRate));
            ValidateNeedRate(SleepRate, nameof(SleepRate));
            ValidateNeedRate(SocialRate, nameof(SocialRate));
            ValidateNeedRate(ComfortRate, nameof(ComfortRate));
            ValidateNeedRate(FunRate, nameof(FunRate));
            ValidateNeedRate(BladderRate, nameof(BladderRate));
        }

        static void ValidateNeedRate(float Rate, string Name)
        {
            if (float.IsNaN(Rate) || float.IsInfinity(Rate) || Rate < 0f)
            {
                throw new InvalidDataException("Personality " + Name + " must be finite and non-negative.");
            }
        }

        static void WriteNames(BinaryWriter BW, List<string> Names, string ParameterName)
        {
            if (Names == null || Names.Count > byte.MaxValue)
            {
                throw new ArgumentOutOfRangeException(ParameterName, "A personality list can contain at most 255 entries.");
            }

            BW.Write((byte)Names.Count);
            foreach (string ActiveName in Names)
            {
                string ActiveName2 = ActiveName;

                string ActiveNameOrDefault;

                if (ActiveName2 != null)
                {
                    ActiveNameOrDefault = ActiveName2;
                }
                else
                {
                    ActiveNameOrDefault = string.Empty;
                }

                BW.Write(ActiveNameOrDefault);
            }
        }

        static List<string> ReadNames(BinaryReader BR)
        {
            byte NameCount = BR.ReadByte();
            List<string> ListNames = new List<string>(NameCount);
            for (int I = 0; I < NameCount; ++I)
            {
                ListNames.Add(BR.ReadString());
            }

            return ListNames;
        }

        public override string ToString()
        {
            if (string.IsNullOrEmpty(Name))
            {
                return "Unnamed Personality";
            }
            else
            {
                return Name;
            }
        }

        public static float FightDistance(CombatTaste Taste, float WeaponNear, float WeaponFar)
        {
            if (WeaponFar < WeaponNear)
            {
                WeaponFar = WeaponNear;
            }

            float Wanted;
            if (Taste == CombatTaste.Snipe)
            {
                Wanted = WeaponFar;
            }
            else
            {
                Wanted = WeaponNear;
            }
            if (Wanted < WeaponNear)
            {
                Wanted = WeaponNear;
            }

            if (Wanted > WeaponFar)
            {
                Wanted = WeaponFar;
            }

            return Wanted;
        }

        public static RouteStyle RouteFor(CombatTaste Taste)
        {
            if (Taste == CombatTaste.Hide)
            {
                return RouteStyle.Covered;
            }

            if (Taste == CombatTaste.BehindTheirLines)
            {
                return RouteStyle.Flank;
            }

            return RouteStyle.Direct;
        }

        #region Properties

        [Category("Travel"),
        Description("Road preference from -1 (prefer off-road) to 1 (prefer roads). Neutral is 0; multiple personalities are averaged.")]
        public float RoadPreference
        {
            get
            {
                return _RoadPreference;
            }
        
            set
            {
                _RoadPreference = value;
            }
        }
        [Category("Need Rates"),
        Description("Multiplier for all progressing needs. Per-need rates multiply this value; 0 stops progression.")]
        public float NeedRate
        {
            get
            {
                return _NeedRate;
            }
        
            set
            {
                _NeedRate = value;
            }
        }
        [Category("Need Rates")]
        public float HungerRate
        {
            get
            {
                return _HungerRate;
            }
        
            set
            {
                _HungerRate = value;
            }
        }
        [Category("Need Rates")]
        public float HygieneRate
        {
            get
            {
                return _HygieneRate;
            }
        
            set
            {
                _HygieneRate = value;
            }
        }
        [Category("Need Rates")]
        public float SleepRate
        {
            get
            {
                return _SleepRate;
            }
        
            set
            {
                _SleepRate = value;
            }
        }
        [Category("Need Rates")]
        public float SocialRate
        {
            get
            {
                return _SocialRate;
            }
        
            set
            {
                _SocialRate = value;
            }
        }
        [Category("Need Rates")]
        public float ComfortRate
        {
            get
            {
                return _ComfortRate;
            }
        
            set
            {
                _ComfortRate = value;
            }
        }
        [Category("Need Rates")]
        public float FunRate
        {
            get
            {
                return _FunRate;
            }
        
            set
            {
                _FunRate = value;
            }
        }
        [Category("Need Rates")]
        public float BladderRate
        {
            get
            {
                return _BladderRate;
            }
        
            set
            {
                _BladderRate = value;
            }
        }
        [Category("Needs"),
        Description("Added to the default hunger trigger. Negative values make the character eat sooner.")]
        public int HungerThresholdAdjustment
        {
            get
            {
                return _HungerThresholdAdjustment;
            }
        
            set
            {
                _HungerThresholdAdjustment = value;
            }
        }
        [Category("Needs"),
        Description("Added to the default social trigger. Negative values make the character seek company sooner.")]
        public int SocialThresholdAdjustment
        {
            get
            {
                return _SocialThresholdAdjustment;
            }
        
            set
            {
                _SocialThresholdAdjustment = value;
            }
        }
        [Category("Needs"),
        Description("Added to the default comfort trigger. Negative values make the character seek comfort sooner.")]
        public int ComfortThresholdAdjustment
        {
            get
            {
                return _ComfortThresholdAdjustment;
            }
        
            set
            {
                _ComfortThresholdAdjustment = value;
            }
        }
        [Category("Needs"),
        Description("Added to the default fun trigger. Negative values make the character seek entertainment sooner.")]
        public int FunThresholdAdjustment
        {
            get
            {
                return _FunThresholdAdjustment;
            }
        
            set
            {
                _FunThresholdAdjustment = value;
            }
        }
        [Category("Needs"),
        Description("Added to the default sleep trigger. Negative values make the character sleep sooner; positive values make them wait longer.")]
        public int SleepThresholdAdjustment
        {
            get
            {
                return _SleepThresholdAdjustment;
            }
        
            set
            {
                _SleepThresholdAdjustment = value;
            }
        }
        [Category("Needs"),
        Description("Added to the default hygiene trigger. Negative values make the character wash sooner; positive values make them wait longer.")]
        public int HygieneThresholdAdjustment
        {
            get
            {
                return _HygieneThresholdAdjustment;
            }
        
            set
            {
                _HygieneThresholdAdjustment = value;
            }
        }
        [Category("Needs"),
        Description("Added to the default bladder trigger. Negative values make the character seek a toilet sooner.")]
        public int BladderThresholdAdjustment
        {
            get
            {
                return _BladderThresholdAdjustment;
            }
        
            set
            {
                _BladderThresholdAdjustment = value;
            }
        }
        [Category("Needs"),
        Description("Relative influence of Social satisfaction on Happiness. Use 1 for normal influence and larger values for a more social character.")]
        public float HappinessSocialWeight
        {
            get
            {
                return _HappinessSocialWeight;
            }
        
            set
            {
                _HappinessSocialWeight = value;
            }
        }

        #endregion
    }
}
