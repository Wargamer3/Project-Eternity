using System;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class CharacterAIProfile
    {
        public const string ConfigurationFormat = "LifeSimAIProfileV7";
        public const string FolderPath = "Content/Life Sim/AI Profiles/";
        public const string Extension = ".peaiprof";
        private const string KeepDistanceBehaviorName = "Combat Keep Distance";

        public string Name;
        public string Description;
        public List<string> BehaviorSetPaths;
        public List<CharacterBehaviorSet> ListBehaviorSets;
        public List<Personality> ListPersonality;

        public CharacterAIProfile()
        {
            Name = string.Empty;
            Description = string.Empty;
            BehaviorSetPaths = new List<string>();
            ListBehaviorSets = new List<CharacterBehaviorSet>();
            ListPersonality = new List<Personality>();
        }

        public CharacterAIProfile(string FilePath)
            : this()
        {
            using (FileStream FS = new FileStream(FolderPath + FilePath + Extension, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(FS, Encoding.UTF8))
                {
                    Read(BR);
                }
            }
        }

        public CharacterAIProfile(BinaryReader BR)
            : this()
        {
            Read(BR);
        }

        void Read(BinaryReader BR)
        {
            string Format = BR.ReadString();
            if (Format != ConfigurationFormat)
            {
                throw new InvalidDataException("Unsupported AI profile format: " + Format);
            }

            Name = BR.ReadString();
            Description = BR.ReadString();

            byte BehaviorSetCount = BR.ReadByte();
            BehaviorSetPaths = new List<string>(BehaviorSetCount);
            HashSet<string> UniquePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int I = 0; I < BehaviorSetCount; ++I)
            {
                string BehaviorSetPath = BR.ReadString();
                if (string.IsNullOrWhiteSpace(BehaviorSetPath) || !UniquePaths.Add(BehaviorSetPath))
                {
                    throw new InvalidDataException("AI profile contains an empty or duplicate behavior-set path: " + BehaviorSetPath);
                }

                BehaviorSetPaths.Add(BehaviorSetPath);
            }

            byte PersonalityCount = BR.ReadByte();
            ListPersonality = new List<Personality>(PersonalityCount);
            for (int I = 0; I < PersonalityCount; ++I)
            {
                ListPersonality.Add(new Personality(BR));
            }

            if (BR.BaseStream.Position != BR.BaseStream.Length)
            {
                throw new InvalidDataException("AI profile contains unexpected trailing data.");
            }
        }

        // True for the profile of those who shoot instead of closing in.
        public bool FightsFromAfar()
        {
            foreach (Personality OwnPersonality in ListPersonality)
            {
                if (OwnPersonality.HasCombatTaste && OwnPersonality.Taste == CombatTaste.Snipe)
                {
                    return true;
                }
            }

            return false;
        }

        // True for the profile of those who stay behind the others in a fight: they get away from a hostile that comes close.
        public bool KeepsItsDistance()
        {
            foreach (Personality OwnPersonality in ListPersonality)
            {
                if (OwnPersonality.ListGrantedBehaviorNames.Contains(KeepDistanceBehaviorName))
                {
                    return true;
                }
            }

            return false;
        }

        public void LoadBehaviorSets()
        {
            ListBehaviorSets.Clear();
            HashSet<string> UniqueBehaviors = new HashSet<string>();
            foreach (string ActiveBehaviorSetPath in BehaviorSetPaths)
            {
                CharacterBehaviorSet Loaded = new CharacterBehaviorSet(ActiveBehaviorSetPath);
                foreach (LifeSimBehavior ActiveBehavior in Loaded.ListBehaviors)
                {
                    if (!UniqueBehaviors.Add(ActiveBehavior.BehaviorName))
                    {
                        throw new InvalidDataException("AI profile includes a behavior more than once: " + ActiveBehavior.BehaviorName);
                    }
                }

                ListBehaviorSets.Add(Loaded);
            }
        }

        public static void Write(BinaryWriter BW, string Name, string Description, IEnumerable<string> BehaviorSetPaths, IEnumerable<Personality> Personalities)
        {
            if (BW == null)
            {
                throw new ArgumentNullException(nameof(BW));
            }

            if (BehaviorSetPaths == null)
            {
                throw new ArgumentNullException(nameof(BehaviorSetPaths));
            }

            if (Personalities == null)
            {
                throw new ArgumentNullException(nameof(Personalities));
            }

            List<string> ListBehaviorSetPaths = new List<string>(BehaviorSetPaths);
            if (ListBehaviorSetPaths.Count > byte.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(BehaviorSetPaths), "An AI profile cannot contain more than 255 behavior sets.");
            }

            List<Personality> ListPersonalities = new List<Personality>(Personalities);
            if (ListPersonalities.Count > byte.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(Personalities), "An AI profile cannot contain more than 255 personalities.");
            }

            HashSet<string> UniquePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string BehaviorSetPath in ListBehaviorSetPaths)
            {
                if (string.IsNullOrWhiteSpace(BehaviorSetPath) || !UniquePaths.Add(BehaviorSetPath))
                {
                    throw new ArgumentException("AI profiles cannot contain empty or duplicate behavior-set paths.", nameof(BehaviorSetPaths));
                }
            }

            BW.Write(ConfigurationFormat);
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
            BW.Write((byte)ListBehaviorSetPaths.Count);
            foreach (string ActiveBehaviorSetPath in ListBehaviorSetPaths)
            {
                if (string.IsNullOrEmpty(ActiveBehaviorSetPath))
                {
                    throw new ArgumentException("AI profiles cannot contain empty behavior-set paths.", nameof(BehaviorSetPaths));
                }

                BW.Write(ActiveBehaviorSetPath);
            }

            BW.Write((byte)ListPersonalities.Count);
            foreach (Personality ActivePersonality in ListPersonalities)
            {
                if (ActivePersonality == null)
                {
                    throw new ArgumentException("AI profiles cannot contain null personalities.", nameof(Personalities));
                }

                ActivePersonality.WriteConfiguration(BW);
            }
        }
    }

    public class CharacterBehaviorSet
    {
        public const string ConfigurationFormat = "LifeSimBehaviorSetV2";

        public string Name;
        public string Description;
        public List<LifeSimBehavior> ListBehaviors;

        public CharacterBehaviorSet(string FilePath)
        {
            using (FileStream FS = new FileStream("Content/Life Sim/Behavior Sets/" + FilePath + ".pebset", FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(FS, Encoding.UTF8))
                {
                    Read(BR);
                }
            }
        }

        public CharacterBehaviorSet(BinaryReader BR)
        {
            Read(BR);
        }

        void Read(BinaryReader BR)
        {
            string Format = BR.ReadString();
            if (Format != ConfigurationFormat)
            {
                throw new InvalidDataException("Unsupported behavior set format: " + Format);
            }

            Name = BR.ReadString();
            Description = BR.ReadString();

            byte BehaviorCount = BR.ReadByte();
            ListBehaviors = new List<LifeSimBehavior>(BehaviorCount);
            HashSet<string> UniqueBehaviors = new HashSet<string>();
            for (int A = 0; A < BehaviorCount; ++A)
            {
                string BehaviorTypeName = BR.ReadString();
                if (string.IsNullOrWhiteSpace(BehaviorTypeName) || !UniqueBehaviors.Add(BehaviorTypeName))
                {
                    throw new InvalidDataException("Behavior set contains an empty or duplicate behavior: " + BehaviorTypeName);
                }

                if (!string.IsNullOrEmpty(BehaviorTypeName))
                {
                    AIBehavior Prototype;
                    if (!LifeSimCharacterParams.DicBehaviorPrototypeByName.TryGetValue(BehaviorTypeName, out Prototype))
                    {
                        throw new InvalidDataException("Unknown Life Sim behavior type: " + BehaviorTypeName);
                    }

                    LifeSimBehavior ActiveBehavior = Prototype.Copy() as LifeSimBehavior;
                    if (ActiveBehavior == null)
                    {
                        throw new InvalidDataException("Behavior type is not a Life Sim behavior: " + BehaviorTypeName);
                    }

                    ActiveBehavior.ReadConfiguration(BR);

                    ListBehaviors.Add(ActiveBehavior);
                }
            }

            if (BR.BaseStream.Position != BR.BaseStream.Length)
            {
                throw new InvalidDataException("Behavior set contains unexpected trailing data.");
            }
        }

        public static void Write(BinaryWriter BW, string Name, string Description, IEnumerable<AIBehavior> Behaviors)
        {
            if (BW == null)
            {
                throw new ArgumentNullException(nameof(BW));
            }

            if (Behaviors == null)
            {
                throw new ArgumentNullException(nameof(Behaviors));
            }

            List<AIBehavior> ListBehaviors = new List<AIBehavior>(Behaviors);
            if (ListBehaviors.Count > byte.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(Behaviors), "A behavior set cannot contain more than 255 behaviors.");
            }

            HashSet<string> UniqueBehaviors = new HashSet<string>();
            foreach (AIBehavior ActiveBehavior in ListBehaviors)
            {
                if (ActiveBehavior == null)
                {
                    throw new ArgumentException("Behavior sets cannot contain empty behavior entries.", nameof(Behaviors));
                }

                if (string.IsNullOrWhiteSpace(ActiveBehavior.BehaviorName) || !UniqueBehaviors.Add(ActiveBehavior.BehaviorName))
                {
                    throw new ArgumentException("Behavior sets cannot contain empty or duplicate behavior names.", nameof(Behaviors));
                }
            }

            BW.Write(ConfigurationFormat);
            string Name3 = Name;

            string NameOrDefault2;

            if (Name3 != null)
            {
                NameOrDefault2 = Name3;
            }
            else
            {
                NameOrDefault2 = string.Empty;
            }

            BW.Write(NameOrDefault2);
            string Description3 = Description;

            string DescriptionOrDefault2;

            if (Description3 != null)
            {
                DescriptionOrDefault2 = Description3;
            }
            else
            {
                DescriptionOrDefault2 = string.Empty;
            }

            BW.Write(DescriptionOrDefault2);
            BW.Write((byte)ListBehaviors.Count);
            foreach (AIBehavior ActiveBehavior in ListBehaviors)
            {
                BW.Write(ActiveBehavior.BehaviorName);
                ActiveBehavior.WriteConfiguration(BW);
            }
        }
    }

    public abstract class AIBehavior
    {
        public readonly string GoalName;
        public readonly string BehaviorName;
        private int _ActionCost;
        private int _Urgency;
        private int _WeightAdjustment;
        private int _Precision;

        [Browsable(false)]
        public int EligibilityWeight { get; set; }

        // How far past its threshold the need this behavior answers is. The precondition sets it; the selection adds it to the weight and to the urgency.
        [Browsable(false)]
        public int NeedSeverity { get; set; }

        // Set by the precondition when the behavior answers a vital need that passed its threshold: personality weights cannot take away the last such option.
        [Browsable(false)]
        public bool AnswersCriticalNeed { get; set; }

        [Browsable(false)]
        public string BehaviorLogicPath { get; set; }

        public AIBehavior(string GoalName, string BehaviorName)
        {
            this.GoalName = GoalName;
            this.BehaviorName = BehaviorName;
        }

        public abstract AIBehavior Copy();

        protected void CopyTo(AIBehavior Clone)
        {
            Clone.ActionCost = ActionCost;
            Clone.Urgency = Urgency;
            Clone.EligibilityWeight = EligibilityWeight;
            Clone.WeightAdjustment = WeightAdjustment;
            Clone.Precision = Precision;
            Clone.BehaviorLogicPath = BehaviorLogicPath;
        }

        public virtual void WriteConfiguration(BinaryWriter BW)
        {
            ValidateConfiguration();
            BW.Write(ActionCost);
            BW.Write(Urgency);
            BW.Write(EligibilityWeight);
            BW.Write(WeightAdjustment);
            BW.Write(Precision);
            string BehaviorLogicPath2 = BehaviorLogicPath;

            string BehaviorLogicPathOrDefault;

            if (BehaviorLogicPath2 != null)
            {
                BehaviorLogicPathOrDefault = BehaviorLogicPath2;
            }
            else
            {
                BehaviorLogicPathOrDefault = string.Empty;
            }

            BW.Write(BehaviorLogicPathOrDefault);
        }

        public virtual void ReadConfiguration(BinaryReader BR)
        {
            ActionCost = BR.ReadInt32();
            Urgency = BR.ReadInt32();
            EligibilityWeight = BR.ReadInt32();
            WeightAdjustment = BR.ReadInt32();
            Precision = BR.ReadInt32();
            BehaviorLogicPath = BR.ReadString();
            ValidateConfiguration();
        }

        void ValidateConfiguration()
        {
            if (ActionCost < 0 || Precision < 0)
            {
                throw new InvalidDataException("Behavior " + BehaviorName + " must have non-negative action cost and precision.");
            }
        }

        /// <summary>
        /// Called when action finished executing. If an action is complex, return other actions that need to be executed first.
        /// </summary>
        /// <param name="Map"></param>
        /// <returns></returns>
        public abstract List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map);

        // The plan it was chosen for. A behavior that made its plan to know whether it can act gives that one.
        public virtual List<AutomatedAction> GetChosenPlan(NavMapGameManager Map)
        {
            return GetAIExecutionPlan(Map);
        }

        /// <summary>
        /// //Called when something happen, could be a certain time passed or an interaction.
        /// </summary>
        /// <param name="Event"></param>
        /// <param name="Map"></param>
        public abstract void UpdatePrecondition(string Event, NavMapGameManager Map);


        public static Dictionary<string, AIBehavior> LoadFromAssembly(Assembly ActiveAssembly, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, AIBehavior> DicBehaviorPrototypeByName = new Dictionary<string, AIBehavior>();

            List<AIBehavior> ListBehaviors = ReflectionHelper.GetObjectsFromBaseTypes<AIBehavior>(TypeOfRequirement, ActiveAssembly.GetTypes(), Args);

            foreach (AIBehavior ActiveBehavior in ListBehaviors)
            {
                DicBehaviorPrototypeByName.Add(ActiveBehavior.BehaviorName, ActiveBehavior);
            }

            return DicBehaviorPrototypeByName;
        }

        public static Dictionary<string, AIBehavior> LoadFromAssemblyFiles(string[] ArrayFilePath, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, AIBehavior> DicBehaviorPrototypeByName = new Dictionary<string, AIBehavior>();

            for (int F = 0; F < ArrayFilePath.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFilePath[F]);
                if (ActiveAssembly == null)
                {
                    continue;
                }
                foreach (KeyValuePair<string, AIBehavior> ActiveBehavior in LoadFromAssembly(ActiveAssembly, TypeOfRequirement, Args))
                {
                    DicBehaviorPrototypeByName.Add(ActiveBehavior.Key, ActiveBehavior.Value);
                }
            }

            return DicBehaviorPrototypeByName;
        }

        public override string ToString()
        {
            return BehaviorName;
        }

        #region Properties

        [Category("Behavior"),
        Description("Pathfinder action points spent when this behavior is selected.")]
        public int ActionCost
        {
            get
            {
                return _ActionCost;
            }
        
            set
            {
                _ActionCost = value;
            }
        }

        [Category("Behavior"),
        Description("How strongly this behavior interrupts an existing objective.")]
        public int Urgency
        {
            get
            {
                return _Urgency;
            }
        
            set
            {
                _Urgency = value;
            }
        }

        [Category("Behavior"),
        Description("Added to the behavior's eligibility score when its preconditions are met.")]
        public int WeightAdjustment
        {
            get
            {
                return _WeightAdjustment;
            }
        
            set
            {
                _WeightAdjustment = value;
            }
        }

        [Category("Behavior"),
        Description("Whether this behavior is a high-precision standing order.")]
        public int Precision
        {
            get
            {
                return _Precision;
            }
        
            set
            {
                _Precision = value;
            }
        }

        #endregion
    }

    public abstract class LifeSimBehavior : AIBehavior
    {
        protected LifeSimCharacterParams Params;

        protected LifeSimBehavior(string GoalName, string BehaviorName)
            : base(GoalName, BehaviorName)
        {
        }

        public void Init(LifeSimCharacterParams Params)
        {
            this.Params = Params;
        }

        public virtual bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            return false;
        }
    }
}
