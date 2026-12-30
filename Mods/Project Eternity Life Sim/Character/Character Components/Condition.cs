using System;
using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A condition as the content describes it, such as frightened or restrained: the rules a creature with the condition follows. A spell or an effect gives it
    // by name, with its value and duration; the conditions a spell names after itself carry their own rules instead.
    public class Condition
    {
        // What a full night's rest does to the condition.
        public enum RestRecoveries : byte { None, DecreaseByOne, End }

        public string Name;
        public string Description;
        // The paths of the traits whose capabilities and spells the creature can't use, such as the attack and manipulate traits for restrained.
        public List<string> ListTraitToDisable;
        public List<string> ListActionToAdd;

        private string _StatusRolls;
        private int _StatusAmount;
        private string _CircumstanceRolls;
        private int _CircumstanceValue;
        private int _SpeedPenaltyFeet;
        private bool _LosesActionsByValue;
        private string _ActionLossOverlap;
        private bool _LosesReaction;
        private bool _PreventsActions;
        private string _AllowedCapabilityPaths;
        private string _AllowedTraitPaths;
        private string _TraitFlatChecks;
        private string _ForcedBehaviorName;
        private bool _HasNoAllies;
        private string _Flags;
        private int _TargetFlatCheck;
        private int _SightFlatCheck;
        private int _CastFlatCheck;
        private bool _CastFlatCheckAddsValue;
        private string _DefaultClock;
        private bool _EndsOnDamage;
        private int _DamageFlatCheck;
        private bool _EndsOnHostileAction;
        private RestRecoveries _RestRecovery;
        private int _HitPointsLostPerLevel;
        private bool _ReducesDyingThreshold;
        private bool _Help;
        private float _Weight;
        private string _ActionRecoverySave;

        public Condition()
        {
            Name = string.Empty;
            Description = string.Empty;
            ListTraitToDisable = new List<string>();
            _StatusRolls = string.Empty;
            _CircumstanceRolls = string.Empty;
            _ActionLossOverlap = string.Empty;
            _AllowedCapabilityPaths = string.Empty;
            _AllowedTraitPaths = string.Empty;
            _TraitFlatChecks = string.Empty;
            _ActionRecoverySave = string.Empty;
            _ForcedBehaviorName = string.Empty;
            _Flags = string.Empty;
            _DefaultClock = string.Empty;
        }

        public Condition(string ConditionPath)
        {
            FileStream FS = new FileStream("Content/Life Sim/Conditions/" + ConditionPath + ".pec", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();

            byte ListTraitToDisableCount = BR.ReadByte();
            ListTraitToDisable = new List<string>(ListTraitToDisableCount);
            for (int T = 0; T < ListTraitToDisableCount; ++T)
            {
                ListTraitToDisable.Add(BR.ReadString());
            }

            _StatusRolls = BR.ReadString();
            _StatusAmount = BR.ReadInt32();
            _CircumstanceRolls = BR.ReadString();
            _CircumstanceValue = BR.ReadInt32();
            _SpeedPenaltyFeet = BR.ReadInt32();
            _LosesActionsByValue = BR.ReadBoolean();
            _ActionLossOverlap = BR.ReadString();
            _LosesReaction = BR.ReadBoolean();
            _PreventsActions = BR.ReadBoolean();
            _AllowedCapabilityPaths = BR.ReadString();
            _AllowedTraitPaths = BR.ReadString();
            _TraitFlatChecks = BR.ReadString();
            _ForcedBehaviorName = BR.ReadString();
            _HasNoAllies = BR.ReadBoolean();
            _Flags = BR.ReadString();
            _TargetFlatCheck = BR.ReadInt32();
            _SightFlatCheck = BR.ReadInt32();
            _CastFlatCheck = BR.ReadInt32();
            _CastFlatCheckAddsValue = BR.ReadBoolean();
            _DefaultClock = BR.ReadString();
            _EndsOnDamage = BR.ReadBoolean();
            _DamageFlatCheck = BR.ReadInt32();
            _EndsOnHostileAction = BR.ReadBoolean();
            _RestRecovery = (RestRecoveries)BR.ReadByte();
            _HitPointsLostPerLevel = BR.ReadInt32();
            _ReducesDyingThreshold = BR.ReadBoolean();
            _Help = BR.ReadBoolean();
            _Weight = BR.ReadSingle();
            _ActionRecoverySave = BR.ReadString();

            BR.Close();
            FS.Close();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Description);
            BW.Write((byte)ListTraitToDisable.Count);
            foreach (string DisabledTrait in ListTraitToDisable)
            {
                BW.Write(DisabledTrait);
            }

            BW.Write(_StatusRolls);
            BW.Write(_StatusAmount);
            BW.Write(_CircumstanceRolls);
            BW.Write(_CircumstanceValue);
            BW.Write(_SpeedPenaltyFeet);
            BW.Write(_LosesActionsByValue);
            BW.Write(_ActionLossOverlap);
            BW.Write(_LosesReaction);
            BW.Write(_PreventsActions);
            BW.Write(_AllowedCapabilityPaths);
            BW.Write(_AllowedTraitPaths);
            BW.Write(_TraitFlatChecks);
            BW.Write(_ForcedBehaviorName);
            BW.Write(_HasNoAllies);
            BW.Write(_Flags);
            BW.Write(_TargetFlatCheck);
            BW.Write(_SightFlatCheck);
            BW.Write(_CastFlatCheck);
            BW.Write(_CastFlatCheckAddsValue);
            BW.Write(_DefaultClock);
            BW.Write(_EndsOnDamage);
            BW.Write(_DamageFlatCheck);
            BW.Write(_EndsOnHostileAction);
            BW.Write((byte)_RestRecovery);
            BW.Write(_HitPointsLostPerLevel);
            BW.Write(_ReducesDyingThreshold);
            BW.Write(_Help);
            BW.Write(_Weight);
            BW.Write(_ActionRecoverySave);
        }

        // Gives the condition the rules of this content. The condition keeps the duration it carries, and takes the default clock when it carries none.
        // The flags of what gives the condition join its own, as a sickness that also turns the creature against its allies.
        public void ApplyRules(RollCondition GivenCondition)
        {
            GivenCondition.Status = _StatusRolls;
            GivenCondition.StatusAmount = _StatusAmount;
            GivenCondition.Circumstance = _CircumstanceRolls;
            GivenCondition.CircumstanceValue = _CircumstanceValue;
            GivenCondition.Speed = _SpeedPenaltyFeet;
            if (_LosesActionsByValue)
            {
                GivenCondition.Actions = GivenCondition.Value;
            }

            GivenCondition.ActionLossOverlap = _ActionLossOverlap;
            GivenCondition.LosesReaction = _LosesReaction;
            GivenCondition.PreventsActions = _PreventsActions;
            GivenCondition.Flag = AddFlags(_Flags, GivenCondition.Flag);
            GivenCondition.FlatCheck = _TargetFlatCheck;
            GivenCondition.SightCheck = _SightFlatCheck;
            GivenCondition.CastCheck = _CastFlatCheck;
            if (_CastFlatCheck > 0 && _CastFlatCheckAddsValue)
            {
                GivenCondition.CastCheck += GivenCondition.Value;
            }

            GivenCondition.EndsOnDamage = _EndsOnDamage;
            GivenCondition.Help = _Help;
            GivenCondition.Weight = _Weight;
            if (string.IsNullOrEmpty(GivenCondition.Clock))
            {
                GivenCondition.Clock = _DefaultClock;
            }
        }

        private static string AddFlags(string Flags, string AddedFlags)
        {
            string AllFlags = Flags;
            foreach (string AddedFlag in AddedFlags.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (AllFlags.Length == 0)
                {
                    AllFlags = AddedFlag;
                }
                else if (!BattleCondition.Listed(AllFlags, AddedFlag))
                {
                    AllFlags += "," + AddedFlag;
                }
            }

            return AllFlags;
        }

        // True when the condition keeps the creature from using the capability: one of the traits it has for the creature is disabled and the capability is not one
        // left allowed.
        public bool DisablesCapability(CharacterCapability Capability, List<string> ListActionTrait)
        {
            if (IsListed(_AllowedCapabilityPaths, Capability.RelativePath))
            {
                return false;
            }

            return BattleCondition.Listed(_Flags, ConditionRules.OnlyAllowedActionsFlag) || DisablesTraits(ListActionTrait);
        }

        // True when the condition forbids actions with one of the traits, such as the traits a version of a spell adds, and none of the traits it lets through.
        public bool DisablesTraits(List<string> ListActionTrait)
        {
            bool HasDisabledTrait = false;
            foreach (string ActionTrait in ListActionTrait)
            {
                if (IsListed(_AllowedTraitPaths, ActionTrait))
                {
                    return false;
                }

                HasDisabledTrait = HasDisabledTrait || ListTraitToDisable.Contains(ActionTrait);
            }

            return HasDisabledTrait;
        }

        // The DC of the flat check the creature attempts before the action for one of its traits, or for a spell without one. 0 when none applies.
        public int GetTraitFlatCheck(CreatureAction CheckedAction)
        {
            int HighestDifficulty = 0;
            foreach (string TraitCheck in _TraitFlatChecks.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                int Separator = TraitCheck.LastIndexOf('=');
                if (CheckedAction.FollowsTraitRule(TraitCheck.Substring(0, Separator).Trim()))
                {
                    HighestDifficulty = Math.Max(HighestDifficulty, int.Parse(TraitCheck.Substring(Separator + 1).Trim()));
                }
            }

            return HighestDifficulty;
        }

        private static bool IsListed(string List, string Path)
        {
            foreach (string ListedPath in List.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(ListedPath, Path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        #region Properties

        [Category("Penalties")]
        [Description("Rolls the condition gives a status penalty to, separated by commas, such as Attack,AC,Fortitude,Reflex,Will,Perception,Spell,DEX,STR.")]
        [DefaultValue("")]
        public string StatusRolls
        {
            get
            {
                return _StatusRolls;
            }
            set
            {
                _StatusRolls = value;
            }
        }

        [Category("Penalties")]
        [Description("Size of the status penalty. 0 for the condition's value, such as frightened 2.")]
        [DefaultValue(0)]
        public int StatusAmount
        {
            get
            {
                return _StatusAmount;
            }
            set
            {
                _StatusAmount = value;
            }
        }

        [Category("Penalties")]
        [Description("Rolls the condition gives a circumstance penalty to, separated by commas, such as AC.")]
        [DefaultValue("")]
        public string CircumstanceRolls
        {
            get
            {
                return _CircumstanceRolls;
            }
            set
            {
                _CircumstanceRolls = value;
            }
        }

        [Category("Penalties")]
        [Description("Size of the circumstance penalty.")]
        [DefaultValue(0)]
        public int CircumstanceValue
        {
            get
            {
                return _CircumstanceValue;
            }
            set
            {
                _CircumstanceValue = value;
            }
        }

        [Category("Penalties")]
        [Description("Speed penalty in feet.")]
        [DefaultValue(0)]
        public int SpeedPenaltyFeet
        {
            get
            {
                return _SpeedPenaltyFeet;
            }
            set
            {
                _SpeedPenaltyFeet = value;
            }
        }

        [Category("Actions")]
        [Description("True when the creature loses as many actions as the condition's value, as slowed and stunned.")]
        [DefaultValue(false)]
        public bool LosesActionsByValue
        {
            get
            {
                return _LosesActionsByValue;
            }
            set
            {
                _LosesActionsByValue = value;
            }
        }

        [Category("Actions")]
        [Description("Condition whose lost actions overlap these ones, such as Slowed for stunned. Empty for none.")]
        [DefaultValue("")]
        public string ActionLossOverlap
        {
            get
            {
                return _ActionLossOverlap;
            }
            set
            {
                _ActionLossOverlap = value;
            }
        }

        [Category("Actions")]
        [Description("True when the creature can't use reactions.")]
        [DefaultValue(false)]
        public bool LosesReaction
        {
            get
            {
                return _LosesReaction;
            }
            set
            {
                _LosesReaction = value;
            }
        }

        [Category("Actions")]
        [Description("True when the creature can't act at all.")]
        [DefaultValue(false)]
        public bool PreventsActions
        {
            get
            {
                return _PreventsActions;
            }
            set
            {
                _PreventsActions = value;
            }
        }

        [Category("Actions")]
        [Description("Paths of the capabilities the disabled traits leave allowed, separated by |, such as Escape for restrained.")]
        [DefaultValue("")]
        public string AllowedCapabilityPaths
        {
            get
            {
                return _AllowedCapabilityPaths;
            }
            set
            {
                _AllowedCapabilityPaths = value;
            }
        }

        [Category("Actions")]
        [Description("Paths of the traits whose actions the creature can still use, whatever their other traits, separated by |: the rage trait while raging.")]
        [DefaultValue("")]
        public string AllowedTraitPaths
        {
            get
            {
                return _AllowedTraitPaths;
            }
            set
            {
                _AllowedTraitPaths = value;
            }
        }

        [Category("Actions")]
        [Description("Flat checks before the creature's actions with a trait, as TraitPath=DC separated by |: auditory at DC 5 for deafened. With a minus sign before the trait, before the spells without it: -Subtle=5. A failure loses the action.")]
        [DefaultValue("")]
        public string TraitFlatChecks
        {
            get
            {
                return _TraitFlatChecks;
            }
            set
            {
                _TraitFlatChecks = value;
            }
        }

        [Category("Actions")]
        [Description("Name of the combat behavior that takes the creature's turns, even a player's, such as Combat Flee for fleeing. Empty for none.")]
        [DefaultValue("")]
        public string ForcedBehaviorName
        {
            get
            {
                return _ForcedBehaviorName;
            }
            set
            {
                _ForcedBehaviorName = value;
            }
        }

        [Category("Senses")]
        [Description("Flags the rules read, separated by commas, such as Off-guard, Prone, Immobilized or Concealed.")]
        [DefaultValue("")]
        public string Flags
        {
            get
            {
                return _Flags;
            }
            set
            {
                _Flags = value;
            }
        }

        [Category("Senses")]
        [Description("Flat check DC to target the creature, as concealed. 0 for none.")]
        [DefaultValue(0)]
        public int TargetFlatCheck
        {
            get
            {
                return _TargetFlatCheck;
            }
            set
            {
                _TargetFlatCheck = value;
            }
        }

        [Category("Senses")]
        [Description("Flat check DC of the creature's own attacks and targeted spells, as dazzled or blinded. 0 for none.")]
        [DefaultValue(0)]
        public int SightFlatCheck
        {
            get
            {
                return _SightFlatCheck;
            }
            set
            {
                _SightFlatCheck = value;
            }
        }

        [Category("Senses")]
        [Description("Flat check DC to cast a spell. 0 for none.")]
        [DefaultValue(0)]
        public int CastFlatCheck
        {
            get
            {
                return _CastFlatCheck;
            }
            set
            {
                _CastFlatCheck = value;
            }
        }

        [Category("Senses")]
        [Description("True when the condition's value adds to the flat check to cast, as stupefied.")]
        [DefaultValue(false)]
        public bool CastFlatCheckAddsValue
        {
            get
            {
                return _CastFlatCheckAddsValue;
            }
            set
            {
                _CastFlatCheckAddsValue = value;
            }
        }

        [Category("Duration")]
        [Description("Clock of the condition when the effect that gives it sets none, such as End for frightened, ActionRecovery for stunned or Source for off-guard. Empty to keep it.")]
        [DefaultValue("")]
        public string DefaultClock
        {
            get
            {
                return _DefaultClock;
            }
            set
            {
                _DefaultClock = value;
            }
        }

        [Category("Duration")]
        [Description("True when the condition ends as soon as the creature takes damage, as unconscious.")]
        [DefaultValue(false)]
        public bool EndsOnDamage
        {
            get
            {
                return _EndsOnDamage;
            }
            set
            {
                _EndsOnDamage = value;
            }
        }

        [Category("Duration")]
        [Description("Flat check DC the creature attempts each time it takes damage, ending the condition on a success, as 11 for confused. 0 for none.")]
        [DefaultValue(0)]
        public int DamageFlatCheck
        {
            get
            {
                return _DamageFlatCheck;
            }
            set
            {
                _DamageFlatCheck = value;
            }
        }

        [Category("Duration")]
        [Description("True when the condition ends once a hostile action is used against the creature, as fascinated.")]
        [DefaultValue(false)]
        public bool EndsOnHostileAction
        {
            get
            {
                return _EndsOnHostileAction;
            }
            set
            {
                _EndsOnHostileAction = value;
            }
        }

        [Category("Duration")]
        [Description("What a full night's rest does to the condition: nothing, its value drops by 1 as drained and doomed, or it ends as fatigued.")]
        [DefaultValue(RestRecoveries.None)]
        public RestRecoveries RestRecovery
        {
            get
            {
                return _RestRecovery;
            }
            set
            {
                _RestRecovery = value;
            }
        }

        [Category("Health")]
        [Description("Hit Points the creature loses, and its maximum Hit Points lowered, per level and per point of value, as drained.")]
        [DefaultValue(0)]
        public int HitPointsLostPerLevel
        {
            get
            {
                return _HitPointsLostPerLevel;
            }
            set
            {
                _HitPointsLostPerLevel = value;
            }
        }

        [Category("Health")]
        [Description("True when the condition's value lowers the dying value at which the creature dies, as doomed.")]
        [DefaultValue(false)]
        public bool ReducesDyingThreshold
        {
            get
            {
                return _ReducesDyingThreshold;
            }
            set
            {
                _ReducesDyingThreshold = value;
            }
        }

        [Category("AI")]
        [Description("True when the condition helps the creature that has it, as concealed.")]
        [DefaultValue(false)]
        public bool Help
        {
            get
            {
                return _Help;
            }
            set
            {
                _Help = value;
            }
        }

        [Category("AI")]
        [Description("The share of its turn, in percent, the AI counts a foe to lose for each point of the condition besides what its other rules take, as 100 for one that flees. 0 when they say it all.")]
        [DefaultValue(0f)]
        public float Weight
        {
            get
            {
                return _Weight;
            }
            set
            {
                _Weight = value;
            }
        }

        [Category("Recovery")]
        [Description("The save the creature can spend an action on to lower the condition by 1, or 2 on a critical success, against the DC of the effect that gave it, as retching when sickened. Empty for none.")]
        [DefaultValue("")]
        public string ActionRecoverySave
        {
            get
            {
                return _ActionRecoverySave;
            }
            set
            {
                _ActionRecoverySave = value;
            }
        }

        [Category("Actions")]
        [Description("True when the creature treats no one as its ally, as confused: every other creature is hostile to it, though they may not see it that way.")]
        [DefaultValue(false)]
        public bool HasNoAllies
        {
            get
            {
                return _HasNoAllies;
            }
            set
            {
                _HasNoAllies = value;
            }
        }

        #endregion
    }
}
