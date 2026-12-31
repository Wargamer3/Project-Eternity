using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;
using ProjectEternity.Core.Graphics.Importing;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{

    [FirstUpdateMethods(nameof(UpdatePerception), nameof(AdvanceNeeds), nameof(AdvanceNeed))]
    public sealed class CharacterAI
    {
        private enum Needs { Hunger, Hygiene, Sleep, Social, Comfort, Fun, Bladder }

        private readonly PlayerCharacter Character;

        public const string MoveGoal = "Move";
        public const string MoveChunkObjective = "Move Chunk";
        internal const string PickEvent = "Pick";
        internal double UrgencyCooldown;
        double DungeonHygieneCost;
        internal const double PerceptionIntervalSeconds = 0.25;
        // How many looks around someone takes between two looks at those who are far.
        private const int FarLookInterval = 4;
        // So that those who came into the world together don't all look far at the same time.
        private static int NextFarLookPhase;
        double PerceptionCooldown;
        MapInfo LastPerceivedArea;
        internal Dictionary<string, List<AIBehavior>> DicBehaviorsByGoal;
        internal Dictionary<string, object> DicObjectiveByName;
        public Dictionary<string, int> DicGoalByPriority;
        public List<string> ListAvailableGoal;
        public string PrimaryGoal;//Fallback in case actions get interrupted
        public bool CanChangeAIPrimaryGoal;
        public bool AIControlled;
        internal double AITimer;
        public List<Personality> ListPersonality;
        // Those of ListPersonality it has for the length of an action fight only.
        private readonly List<Personality> ListPartyPersonality;
        public List<AIBehavior> ListGrantedAutonomousBehaviors;
        public CharacterBelief Belief;
        // One that gave up a fight leaves its foes alone for this long, in seconds, as long as they stay away from it.
        public double TruceRemaining;
        public bool CopyLinksFromWorld;
        public float PerceptionRadius;
        private int LooksUntilFar;
        public bool TurnBased;
        public int ActionPointsRemaining;
        public const double IdleRetrySeconds = 60;
        public const int ShortTermUrgencyMargin = 10;
        public const int HighPrecisionUrgencyMargin = 20;
        public const int CriticalHunger = 80;
        public const int CriticalSleep = 80;
        public const int CriticalHygiene = 80;
        public const int CriticalSocial = 80;
        public const int CriticalComfort = 80;
        public const int CriticalFun = 80;
        public const int CriticalBladder = 80;
        public const string DefaultAIProfilePath = "Default";
        // What a companion takes on beside a player in an action fight. Only the personalities of the profile count.
        public const string PartyAIProfilePath = "Party";
        public string AIProfilePath = string.Empty;
        public CharacterAIProfile AIProfile;
        double HungerRemainder;
        double HygieneRemainder;
        double SleepRemainder;
        double SocialRemainder;
        double ComfortRemainder;
        double FunRemainder;
        double BladderRemainder;
        public int Intelligence;//used for AI

        public bool AIPrimaryGoalReached => Character.Orders.ListAIObjective.Count == 0 && Character.Orders.ListCurrentAIObjectiveStep.Count == 0;

        public int HungerBehaviorThreshold => GetNeedThreshold(Needs.Hunger, CriticalHunger);

        public int HygieneBehaviorThreshold => GetNeedThreshold(Needs.Hygiene, CriticalHygiene);

        public int SleepBehaviorThreshold => GetNeedThreshold(Needs.Sleep, CriticalSleep);

        public int SocialBehaviorThreshold => GetNeedThreshold(Needs.Social, CriticalSocial);

        public int ComfortBehaviorThreshold => GetNeedThreshold(Needs.Comfort, CriticalComfort);

        public int FunBehaviorThreshold => GetNeedThreshold(Needs.Fun, CriticalFun);

        public int BladderBehaviorThreshold => GetNeedThreshold(Needs.Bladder, CriticalBladder);

        internal CharacterAI(PlayerCharacter Character)
        {
            this.Character = Character;
            DicBehaviorsByGoal = new Dictionary<string, List<AIBehavior>>();
            DicObjectiveByName = new Dictionary<string, object>();
            ListPersonality = new List<Personality>();
            ListPartyPersonality = new List<Personality>();
            ListGrantedAutonomousBehaviors = new List<AIBehavior>();
            Belief = new CharacterBelief();
            PerceptionRadius = 64;
            LooksUntilFar = NextFarLookPhase % FarLookInterval;
            NextFarLookPhase++;
        }

        // How far past the threshold a need is, for the behaviors that answer it.
        public static int GetNeedSeverity(int NeedValue, int BehaviorThreshold)
        {
            return Math.Max(0, Math.Min(100, NeedValue) - BehaviorThreshold);
        }

        public int BillActionCost(AIBehavior Behavior)
        {
            if (Behavior.GoalName == MoveGoal)
            {
                return 1;
            }

            return Behavior.ActionCost;
        }

        // 0 for a need a spell keeps from growing, as the dirt that slides off a groomed companion.
        private double GetGrowth(LifeNeeds Need)
        {
            if (Character.ActiveSpells.KeepsNeedSteady(Need))
            {
                return 0d;
            }

            return 1d;
        }

        internal void AdvanceNeeds(GameTime gameTime, bool Dungeon = false)
        {
            double HungerScale = 1d;
            double HygieneScale = 1d;
            double SleepScale = 1d;
            double SocialScale = 1d;
            double ComfortScale = 1d;
            double FunScale = 1d;
            double BladderScale = 1d;
            foreach (Personality ActivePersonality in ListPersonality)
            {
                ActivePersonality.ValidateNeedRates();
                HungerScale *= Convert.ToDouble(ActivePersonality.NeedRate) * ActivePersonality.HungerRate;
                HygieneScale *= Convert.ToDouble(ActivePersonality.NeedRate) * ActivePersonality.HygieneRate;
                SleepScale *= Convert.ToDouble(ActivePersonality.NeedRate) * ActivePersonality.SleepRate;
                SocialScale *= Convert.ToDouble(ActivePersonality.NeedRate) * ActivePersonality.SocialRate;
                ComfortScale *= Convert.ToDouble(ActivePersonality.NeedRate) * ActivePersonality.ComfortRate;
                FunScale *= Convert.ToDouble(ActivePersonality.NeedRate) * ActivePersonality.FunRate;
                BladderScale *= Convert.ToDouble(ActivePersonality.NeedRate) * ActivePersonality.BladderRate;
            }

            HungerScale *= GetGrowth(LifeNeeds.Hunger);
            HygieneScale *= GetGrowth(LifeNeeds.Hygiene);
            SleepScale *= GetGrowth(LifeNeeds.Sleep);
            SocialScale *= GetGrowth(LifeNeeds.Social);
            ComfortScale *= GetGrowth(LifeNeeds.Comfort);
            FunScale *= GetGrowth(LifeNeeds.Fun);
            BladderScale *= GetGrowth(LifeNeeds.Bladder);

            double Seconds = gameTime.ElapsedGameTime.TotalSeconds;
            if (Dungeon)
            {
                Seconds /= 60d;
                double HygieneCost = Seconds * HygieneScale;
                if (!double.IsFinite(HygieneCost) || HygieneCost < 0d)
                {
                    throw new System.InvalidOperationException("Dungeon hygiene progression must be finite and non-negative.");
                }

                DungeonHygieneCost = System.Math.Min(20d, DungeonHygieneCost + HygieneCost);
                AdvanceNeed(ref Character.Hunger, ref HungerRemainder, Seconds * HungerScale);
                AdvanceNeed(ref Character.Sleep, ref SleepRemainder, Seconds * SleepScale);
                return;
            }

            Seconds /= 20d;
            AdvanceNeed(ref Character.Hunger, ref HungerRemainder, Seconds * HungerScale);
            AdvanceNeed(ref Character.Hygiene, ref HygieneRemainder, Seconds * HygieneScale);
            AdvanceNeed(ref Character.Sleep, ref SleepRemainder, Seconds * SleepScale);
            AdvanceNeed(ref Character.Social, ref SocialRemainder, Seconds * SocialScale);
            AdvanceNeed(ref Character.Comfort, ref ComfortRemainder, Seconds * ComfortScale);
            AdvanceNeed(ref Character.Fun, ref FunRemainder, Seconds * FunScale);
            AdvanceNeed(ref Character.Bladder, ref BladderRemainder, Seconds * BladderScale);
        }

        internal void ApplyDungeonHygieneCost()
        {
            if (Character.Hygiene < Motives.Full)
            {
                AdvanceNeed(ref Character.Hygiene, ref HygieneRemainder, DungeonHygieneCost);
                Character.Hygiene = System.Math.Min(Motives.Full, Character.Hygiene);
            }

            if (Character.Hygiene >= Motives.Full)
            {
                HygieneRemainder = 0d;
            }

            DungeonHygieneCost = 0d;
        }

        static void AdvanceNeed(ref int Need, ref double Remainder, double Increase)
        {
            double Total = Remainder + Increase;
            if (!double.IsFinite(Total) || Total < 0d || Total > int.MaxValue)
            {
                throw new System.InvalidOperationException("Personality need progression must be finite, non-negative, and fit in an integer.");
            }

            int Whole = (int)Total;
            Need = checked(Need + Whole);
            Remainder = Total - Whole;
        }

        internal void PushUrgentObjective()
        {
            if (Character.Combat.InPractice)
            {
                return;
            }

            AIObjective Top = Character.Orders.TopObjective();
            if (Top == null)
            {
                return;
            }

            int Margin;
            if (Top.Precision > 0)
            {
                Margin = HighPrecisionUrgencyMargin;
            }
            else
            {
                Margin = ShortTermUrgencyMargin;
            }
            int CurrentUrgency = Top.Urgency;
            List<AIBehavior> ListConsideredBehavior = new List<AIBehavior>();
            List<AIBehavior> ListForbidden;
            foreach (AIBehavior ConsideredBehavior in Character.AISelection.AutonomousBehaviors(out ListForbidden))
            {
                if (!Character.AISelection.IsBehaviorAlreadyQueued(ConsideredBehavior))
                {
                    ListConsideredBehavior.Add(ConsideredBehavior);
                }
            }

            AIDecisionTrace Decision = Character.AISelection.ScoreAIBehaviors(ListConsideredBehavior, "Urgency interruption", ListForbidden);
            Character.AISelection.LastAIDecision = Decision;
            AIBehavior Urgent = null;
            List<AIBehavior> ListMostUrgent = new List<AIBehavior>();
            foreach (AIBehavior ConsideredBehavior in ListConsideredBehavior)
            {
                if (ConsideredBehavior.GoalName == Top.GoalName || ConsideredBehavior.EligibilityWeight <= 0
                    || Character.AISelection.EffectiveUrgency(ConsideredBehavior) < Convert.ToInt64(CurrentUrgency) + Margin)
                {
                    continue;
                }

                if (Urgent == null || Character.AISelection.EffectiveUrgency(ConsideredBehavior) > Character.AISelection.EffectiveUrgency(Urgent))
                {
                    Urgent = ConsideredBehavior;
                    ListMostUrgent.Clear();
                    ListMostUrgent.Add(ConsideredBehavior);
                }
                else if (Character.AISelection.EffectiveUrgency(ConsideredBehavior) == Character.AISelection.EffectiveUrgency(Urgent))
                {
                    ListMostUrgent.Add(ConsideredBehavior);
                }
            }

            Decision.MarkTieSet(ListMostUrgent);
            if (Urgent == null)
            {
                Decision.Select(null, "No eligible behavior exceeded the active objective's urgency threshold.");
                return;
            }

            Decision.Select(Urgent, "Selected the first eligible action with the highest urgency.");
            AIObjective ShortTerm = new AIObjective();
            ShortTerm.GoalName = Urgent.GoalName;
            ShortTerm.ChosenBehavior = Urgent;
            ShortTerm.Urgency = Character.AISelection.EffectiveUrgency(Urgent);
            ShortTerm.Precision = Urgent.Precision;
            ShortTerm.IsFight = Urgent.GoalName == "Fight";
            Character.Orders.PushShortTerm(ShortTerm);
        }

        public void EnterPractice()
        {
            Character.Combat.InPractice = true;
            Character.Orders.RefreshCombatFlag();
        }

        public void LeavePractice()
        {
            Character.Combat.InPractice = false;
            Character.Orders.RefreshCombatFlag();
        }

        // A companion that lives by the default profile falls back, guards itself and helps its friends as the creatures of the dungeons do.
        public void JoinPartyFight()
        {
            if (ListPartyPersonality.Count > 0 || !string.IsNullOrEmpty(AIProfilePath))
            {
                return;
            }

            CharacterAIProfile PartyProfile = new CharacterAIProfile(PartyAIProfilePath);
            foreach (Personality PartyPersonality in PartyProfile.ListPersonality)
            {
                ListPartyPersonality.Add(PartyPersonality);
                ListPersonality.Add(PartyPersonality);
            }
        }

        public void LeavePartyFight()
        {
            foreach (Personality PartyPersonality in ListPartyPersonality)
            {
                ListPersonality.Remove(PartyPersonality);
            }

            ListPartyPersonality.Clear();
        }

        internal void InitAI()
        {
            // A character with no profile of its own lives by the default profile.
            CharacterAIProfile ActiveProfile = AIProfile;
            if (ActiveProfile == null)
            {
                ActiveProfile = new CharacterAIProfile(DefaultAIProfilePath);
                ActiveProfile.LoadBehaviorSets();
            }

            HashSet<string> UniqueBehaviors = new HashSet<string>();
            foreach (Personality ActivePersonality in ActiveProfile.ListPersonality)
            {
                ListPersonality.Add(ActivePersonality.Copy());
            }

            foreach (CharacterBehaviorSet ActiveBehaviorSet in ActiveProfile.ListBehaviorSets)
            {
                foreach (LifeSimBehavior LoadedBehavior in ActiveBehaviorSet.ListBehaviors)
                {
                    if (!UniqueBehaviors.Add(LoadedBehavior.BehaviorName))
                    {
                        throw new InvalidDataException("AI profile includes a behavior more than once: " + LoadedBehavior.BehaviorName);
                    }

                    LifeSimBehavior ActiveBehavior = (LifeSimBehavior)LoadedBehavior.Copy();

                    if (!DicBehaviorsByGoal.ContainsKey(ActiveBehavior.GoalName))
                    {
                        DicBehaviorsByGoal.Add(ActiveBehavior.GoalName, new List<AIBehavior>());
                    }

                    ActiveBehavior.Init(Character.SharedMapContex);

                    DicBehaviorsByGoal[ActiveBehavior.GoalName].Add(ActiveBehavior);
                }
            }
        }

        public void RemoveControl()
        {
            if (Character.Movement.Physics != null)
            {
                Character.Movement.Physics.Release(Character);
            }

            Character.SharedMapContex.User = null;
            AIControlled = true;

            AIObjective Top = Character.Orders.TopObjective();
            if (Top != null)
            {
                Character.Orders.ResumeSteps(Top);
            }
        }

        public void TakeControl(PlayerOverseer NewUser)
        {
            Character.Orders.ReleaseFurnitureReservations();
            Character.SharedMapContex.User = NewUser;
            AIControlled = false;
            Character.Orders.ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            if (Character.Movement.Physics != null)
            {
                Character.Movement.Physics.Adopt(Character);
            }
        }

        public void AddBehavior(AIBehavior NewBehavior)
        {
            List<AIBehavior> ListBehaviors;
            if (!DicBehaviorsByGoal.TryGetValue(NewBehavior.GoalName, out ListBehaviors))
            {
                ListBehaviors = new List<AIBehavior>();
                DicBehaviorsByGoal.Add(NewBehavior.GoalName, ListBehaviors);
            }

            ListBehaviors.Add(NewBehavior);
        }

        public bool HasAnyBehavior()
        {
            foreach (List<AIBehavior> ListBehaviorForGoal in DicBehaviorsByGoal.Values)
            {
                if (ListBehaviorForGoal.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasBehavior(string BehaviorName)
        {
            return BehaviorCount(BehaviorName) > 0;
        }

        public int BehaviorCount(string BehaviorName)
        {
            int Count = 0;
            foreach (List<AIBehavior> ListBehaviorForGoal in DicBehaviorsByGoal.Values)
            {
                foreach (AIBehavior ActiveBehavior in ListBehaviorForGoal)
                {
                    if (ActiveBehavior.BehaviorName == BehaviorName)
                    {
                        Count++;
                    }
                }
            }

            return Count;
        }

        public void AddMapKnowledge(MapInfo mapInfo)
        {
            Belief.LearnArea(mapInfo);
            foreach (ChunkHop Link in mapInfo.ListLink)
            {
                Belief.LearnLink(Link);
            }
        }

        public void SeedBelief()
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            Belief.LearnArea(Here);
            if (!CopyLinksFromWorld)
            {
                return;
            }

            foreach (ChunkHop Link in Here.ListLink)
            {
                Belief.LearnLink(Link);
            }
        }

        public void Perceive()
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            Belief.Perceive(Here, Character.Position, PerceptionRadius, Character);
            LastPerceivedArea = Here;
            PerceptionCooldown = PerceptionIntervalSeconds;
            Character.Navigation.AccountForWhatWasSeen();
        }

        internal void UpdatePerception(GameTime gameTime)
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            TruceRemaining -= gameTime.ElapsedGameTime.TotalSeconds;
            PerceptionCooldown -= gameTime.ElapsedGameTime.TotalSeconds;
            if (Here == LastPerceivedArea && PerceptionCooldown > 0)
            {
                return;
            }

            Belief.Perceive(Here, Character.Position, PerceptionRadius, Character, LooksUntilFar == 0);
            LooksUntilFar = (LooksUntilFar + FarLookInterval - 1) % FarLookInterval;
            LastPerceivedArea = Here;
            PerceptionCooldown = PerceptionIntervalSeconds;
            if (AIControlled)
            {
                Character.Navigation.AccountForWhatWasSeen();
            }
        }

        public List<ChunkHop> GoToLocation(string LocationName)
        {
            MapInfo Start = Character.SharedMapContex.CurrentMapInfo;
            if (Start == null || Belief == null)
            {
                return new List<ChunkHop>();
            }

            string DestinationName = LocationName;
            BelievedObject KnownObject = Belief.FindObject(LocationName);
            if (KnownObject != null && KnownObject.Chunk != null && KnownObject.Chunk.MapMapContainer != null)
            {
                DestinationName = KnownObject.Chunk.MapMapContainer.AreaName;
            }

            return new InterMapMovementAlgorithm().FindHops(Start, DestinationName, Belief);
        }

        // The plan of the behavior the character prefers for this goal. A behavior calls it for a sub-goal right after setting that goal's objective.
        public List<AutomatedAction> GetPlanForGoal(string Goal)
        {
            AIBehavior PreferredBehavior = Character.AISelection.PickAIBehaviorForGoal(Goal);
            if (PreferredBehavior == null)
            {
                return new List<AutomatedAction>();
            }

            return PreferredBehavior.GetAIExecutionPlan(Character.SharedMapContex.RootMapContainer);
        }

        public void SetObjective(string ObjectiveName, object ObjectiveValue)
        {
            if (!DicObjectiveByName.ContainsKey(ObjectiveName))
            {
                DicObjectiveByName.Add(ObjectiveName, ObjectiveValue);
            }
            else
            {
                DicObjectiveByName[ObjectiveName] = ObjectiveValue;
            }
        }

        public void ClearObjective(string ObjectiveName)
        {
            DicObjectiveByName.Remove(ObjectiveName);
        }

        public object GetObjective(string ObjectiveName)
        {
            object ReturnValue;

            if (DicObjectiveByName.TryGetValue(ObjectiveName, out ReturnValue))
            {
                return ReturnValue;
            }
            else
            {
                return null;
            }
        }

        public void GoToLocation(string LocationName, NavMapGameManager Map)
        {
            GoToLocation(LocationName);
        }

        private int GetNeedThreshold(Needs Need, int BaseThreshold)
        {
            long Threshold = BaseThreshold;
            foreach (Personality ActivePersonality in ListPersonality)
            {
                Threshold += GetPersonalityNeedAdjustment(ActivePersonality, Need);
            }

            return Convert.ToInt32(Math.Clamp(Threshold, 0L, 100L));
        }

        private static int GetPersonalityNeedAdjustment(Personality Personality, Needs Need)
        {
            switch (Need)
            {
                case Needs.Hunger:
                    return Personality.HungerThresholdAdjustment;

                case Needs.Hygiene:
                    return Personality.HygieneThresholdAdjustment;

                case Needs.Sleep:
                    return Personality.SleepThresholdAdjustment;

                case Needs.Social:
                    return Personality.SocialThresholdAdjustment;

                case Needs.Comfort:
                    return Personality.ComfortThresholdAdjustment;

                case Needs.Fun:
                    return Personality.FunThresholdAdjustment;

                case Needs.Bladder:
                    return Personality.BladderThresholdAdjustment;

                default:
                    return 0;
            }
        }
    }
}
