using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class AIDecisionCandidate
    {
        internal readonly AIBehavior SourceBehavior;
        public readonly string BehaviorName;
        public readonly string GoalName;
        public readonly int BaseWeight;
        public readonly int PersonalityDelta;
        public readonly int FinalWeight;
        public readonly int Urgency;
        public readonly int Precision;
        public readonly string SuppressionReason;
        public readonly bool WasEvaluated;
        public bool InSelectionTieSet;
        public bool Selected;

        public AIDecisionCandidate(AIBehavior Behavior, int BaseWeight, int PersonalityDelta, int FinalWeight, string SuppressionReason, bool WasEvaluated, int? EffectiveUrgency = null)
        {
            SourceBehavior = Behavior;
            BehaviorName = Behavior.BehaviorName;
            GoalName = Behavior.GoalName;
            this.BaseWeight = BaseWeight;
            this.PersonalityDelta = PersonalityDelta;
            this.FinalWeight = FinalWeight;
            if (EffectiveUrgency != null)
            {
                Urgency = EffectiveUrgency.Value;
            }
            else
            {
                Urgency = Behavior.Urgency;
            }
            Precision = Behavior.Precision;
            this.SuppressionReason = SuppressionReason;
            this.WasEvaluated = WasEvaluated;
        }
    }

    public sealed class AIDecisionTrace
    {
        public readonly string DecisionType;
        public readonly List<AIDecisionCandidate> Candidates;
        public string ChosenBehaviorName;
        public string Outcome;

        public AIDecisionTrace(string DecisionType)
        {
            Candidates = new List<AIDecisionCandidate>();
            this.DecisionType = DecisionType;
            ChosenBehaviorName = string.Empty;
            Outcome = string.Empty;
        }

        public void Select(AIBehavior Behavior, string Outcome)
        {
            if (Behavior == null)
            {
                ChosenBehaviorName = string.Empty;
            }
            else
            {
                ChosenBehaviorName = Behavior.BehaviorName;
            }
            this.Outcome = Outcome;
            foreach (AIDecisionCandidate ActiveCandidate in Candidates)
            {
                if (Behavior != null && ActiveCandidate.SourceBehavior == Behavior)
                {
                    ActiveCandidate.Selected = true;
                }
            }
        }

        public void MarkTieSet(List<AIBehavior> TieSet)
        {
            foreach (AIDecisionCandidate ActiveCandidate in Candidates)
            {
                foreach (AIBehavior ActiveTiedBehavior in TieSet)
                {
                    if (ActiveCandidate.SourceBehavior == ActiveTiedBehavior)
                    {
                        ActiveCandidate.InSelectionTieSet = true;
                        break;
                    }
                }
            }
        }
    }

    public partial class PlayerCharacter
    {
        public AIDecisionTrace LastAIDecision { get; private set; }

        void TryPickIdleGoal(GameTime gameTime)
        {
            if (InPractice)
            {
                return;
            }

            if (AITimer > 0)
            {
                AITimer -= gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer > 0)
                {
                    return;
                }

                AITimer = 0;
            }

            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListCandidates = AutonomousBehaviors(out ListForbidden);
            FurnitureUnavailable = false;
            AIDecisionTrace Decision = ScoreCandidates(ListCandidates, "Idle goal", ListForbidden);
            LastAIDecision = Decision;

            AIBehavior Chosen = SelectBestBehavior(ListCandidates, Decision);
            if (Chosen == null)
            {
                if (FurnitureUnavailable)
                {
                    AITimer = 1d;
                }
                else
                {
                    AITimer = IdleRetrySeconds;
                }
                NavMapGameManager Manager = SharedMapContex.RootMapContainer;
                if (AIProfile == null && Manager != null && !TownLife.Riding(this))
                {
                    HouseholdMind.Act(this, Manager.Home, SimHour);
                    if (TopObjective() != null || Life.Away.Busy)
                    {
                        Decision.Select(null, "No eligible behavior; started default household work.");
                    }
                }

                return;
            }

            AIObjective Bottom = new AIObjective();
            Bottom.GoalName = Chosen.GoalName;
            Bottom.ChosenBehavior = Chosen;
            Bottom.Urgency = EffectiveUrgency(Chosen);
            Bottom.Precision = Chosen.Precision;
            Bottom.IsFight = Chosen.GoalName == "Fight";
            CommitBottom(Bottom);

            if (TurnBased)
            {
                ActionPointsRemaining -= BillActionCost(Chosen);
            }
        }

        internal AIBehavior PickCombatBehavior()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListCandidates = AutonomousBehaviors(out ListForbidden);
            ListCandidates.RemoveAll(ActiveBehavior => !(ActiveBehavior is OverworldCombatBehavior));
            ListForbidden.RemoveAll(ActiveBehavior => !(ActiveBehavior is OverworldCombatBehavior));
            AIDecisionTrace Decision = ScoreCandidates(ListCandidates, "Combat action", ListForbidden);
            LastAIDecision = Decision;
            return SelectBestBehavior(ListCandidates, Decision);
        }

        internal bool HasEligibleCombatStrike()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListCandidates = AutonomousBehaviors(out ListForbidden);
            ListCandidates.RemoveAll(ActiveBehavior => !(ActiveBehavior is OverworldCombatBehavior CombatBehavior) || CombatBehavior.CombatAction != OverworldCombatAction.Strike);
            ScoreCandidates(ListCandidates, "Strike opportunity", new List<AIBehavior>());
            return ListCandidates.Exists(ActiveBehavior => ActiveBehavior.EligibilityWeight > 0);
        }

        AIBehavior SelectBestBehavior(List<AIBehavior> Candidates, AIDecisionTrace Decision)
        {
            List<AIBehavior> ListBest = new List<AIBehavior>();
            int BestWeight = 0;
            int BestUrgency = 0;

            foreach (AIBehavior ActiveCandidate in Candidates)
            {
                if (ActiveCandidate.EligibilityWeight <= 0)
                {
                    continue;
                }

                if (ActiveCandidate.EligibilityWeight > BestWeight)
                {
                    ListBest.Clear();
                    ListBest.Add(ActiveCandidate);
                    BestWeight = ActiveCandidate.EligibilityWeight;
                    BestUrgency = EffectiveUrgency(ActiveCandidate);
                }
                else if (ActiveCandidate.EligibilityWeight == BestWeight && EffectiveUrgency(ActiveCandidate) > BestUrgency)
                {
                    ListBest.Clear();
                    ListBest.Add(ActiveCandidate);
                    BestUrgency = EffectiveUrgency(ActiveCandidate);
                }
                else if (ActiveCandidate.EligibilityWeight == BestWeight && EffectiveUrgency(ActiveCandidate) == BestUrgency)
                {
                    ListBest.Add(ActiveCandidate);
                }
            }

            if (ListBest.Count == 0)
            {
                Decision.Select(null, "No behavior had a positive eligible weight.");
                return null;
            }

            Decision.MarkTieSet(ListBest);
            AIBehavior Chosen = ListBest[RandomHelper.Next(ListBest.Count)];
            Decision.Select(Chosen, "Selected highest weight, then urgency; randomized only when multiple candidates tie.");
            return Chosen;
        }

        List<AIBehavior> AutonomousBehaviors(out List<AIBehavior> Forbidden)
        {
            AcceptGrants();

            List<AIBehavior> ListCandidate = new List<AIBehavior>();
            Forbidden = new List<AIBehavior>();
            foreach (KeyValuePair<string, List<AIBehavior>> ActiveGoal in DicBehaviorsByGoal)
            {
                foreach (AIBehavior ActiveBehavior in ActiveGoal.Value)
                {
                    if (!IsForbidden(ActiveBehavior.BehaviorName))
                    {
                        ListCandidate.Add(ActiveBehavior);
                    }
                    else
                    {
                        Forbidden.Add(ActiveBehavior);
                    }
                }
            }

            foreach (AIBehavior ActiveGrantedBehavior in ListGrantedAutonomousBehaviors)
            {
                if (!IsForbidden(ActiveGrantedBehavior.BehaviorName))
                {
                    ListCandidate.Add(ActiveGrantedBehavior);
                }
                else
                {
                    Forbidden.Add(ActiveGrantedBehavior);
                }
            }

            return ListCandidate;
        }

        void AcceptGrants()
        {
            HashSet<string> Desired = new HashSet<string>();
            foreach (Personality ActivePersonality in ListPersonality)
            {
                foreach (string GrantedName in ActivePersonality.ListGrantedBehaviorNames)
                {
                    if (string.IsNullOrWhiteSpace(GrantedName) || !LifeSimCharacterParams.DicBehaviorPrototypeByName.TryGetValue(GrantedName, out AIBehavior RegisteredBehavior)
                        || !(RegisteredBehavior is LifeSimBehavior))
                    {
                        throw new InvalidDataException("Unknown Life Sim personality behavior grant: " + GrantedName);
                    }

                    Desired.Add(GrantedName);
                }
            }

            ListGrantedAutonomousBehaviors.RemoveAll(ActiveBehavior => !Desired.Contains(ActiveBehavior.BehaviorName) || HasBehavior(ActiveBehavior.BehaviorName));

            foreach (string GrantedName in Desired)
            {
                if (!HasBehaviorNamed(GrantedName))
                {
                    LifeSimBehavior GrantedBehavior = (LifeSimBehavior)LifeSimCharacterParams.DicBehaviorPrototypeByName[GrantedName].Copy();
                    GrantedBehavior.Init(SharedMapContex);
                    ListGrantedAutonomousBehaviors.Add(GrantedBehavior);
                }
            }
        }

        bool HasBehaviorNamed(string BehaviorName)
        {
            foreach (KeyValuePair<string, List<AIBehavior>> ActiveGoal in DicBehaviorsByGoal)
            {
                foreach (AIBehavior ActiveBehavior in ActiveGoal.Value)
                {
                    if (ActiveBehavior.BehaviorName == BehaviorName)
                    {
                        return true;
                    }
                }
            }

            foreach (AIBehavior ActiveGrantedBehavior in ListGrantedAutonomousBehaviors)
            {
                if (ActiveGrantedBehavior.BehaviorName == BehaviorName)
                {
                    return true;
                }
            }

            return false;
        }

        public bool Forbids(string BehaviorName)
        {
            return IsForbidden(BehaviorName);
        }

        bool IsForbidden(string BehaviorName)
        {
            foreach (Personality ActivePersonality in ListPersonality)
            {
                foreach (string ForbiddenName in ActivePersonality.ListForbiddenBehaviorNames)
                {
                    if (ForbiddenName == BehaviorName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        AIDecisionTrace ScoreCandidates(List<AIBehavior> Candidates, string DecisionType, List<AIBehavior> Forbidden)
        {
            AIDecisionTrace Decision = new AIDecisionTrace(DecisionType);
            Dictionary<AIBehavior, int> DicBaseWeights = new Dictionary<AIBehavior, int>();
            Dictionary<AIBehavior, int> DicEligibleWeights = new Dictionary<AIBehavior, int>();
            foreach (AIBehavior ActiveCandidate in Candidates)
            {
                ActiveCandidate.UpdatePrecondition(PickEvent, SharedMapContex.RootMapContainer);
                int Weight = ActiveCandidate.EligibilityWeight;
                DicEligibleWeights.Add(ActiveCandidate, Weight);
                if (Weight > 0)
                {
                    long AdjustedWeight = (long)Weight + ActiveCandidate.WeightAdjustment + NeedSeverity(ActiveCandidate.GoalName);
                    if (AdjustedWeight < 0)
                    {
                        Weight = 0;
                    }
                    else if (AdjustedWeight > int.MaxValue)
                    {
                        Weight = int.MaxValue;
                    }
                    else
                    {
                        Weight = (int)AdjustedWeight;
                    }
                }

                DicBaseWeights.Add(ActiveCandidate, Weight);
            }

            foreach (AIBehavior ActiveCandidate in Candidates)
            {
                int BaseWeight = DicBaseWeights[ActiveCandidate];
                int Delta = WeightDelta(ActiveCandidate.BehaviorName);
                int Adjusted = 0;
                if (DicEligibleWeights[ActiveCandidate] > 0)
                {
                    long AdjustedScore = (long)BaseWeight + Delta;
                    if (AdjustedScore > int.MaxValue)
                    {
                        Adjusted = int.MaxValue;
                    }
                    else if (AdjustedScore > 0)
                    {
                        Adjusted = (int)AdjustedScore;
                    }
                }

                bool CriticalOverride = Adjusted == 0 && DicEligibleWeights[ActiveCandidate] > 0 && IsOnlyCriticalOption(ActiveCandidate, Candidates, DicEligibleWeights);
                if (CriticalOverride)
                {
                    Adjusted = 1;
                }

                string SuppressionReason = string.Empty;
                bool MissedRealTimeWindow = MissesRealTimeWindow(ActiveCandidate);
                bool MissedTurnPoints = MissesTurnPoints(ActiveCandidate);
                if (MissedRealTimeWindow || MissedTurnPoints)
                {
                    Adjusted = 0;
                    if (MissedRealTimeWindow)
                    {
                        SuppressionReason = "Exceeds available real-time window.";
                    }

                    if (MissedTurnPoints)
                    {
                        if (!string.IsNullOrEmpty(SuppressionReason))
                        {
                            SuppressionReason += " ";
                        }

                        SuppressionReason += "Exceeds remaining turn action points.";
                    }
                }
                else if (Adjusted == 0)
                {
                    SuppressionReason = "Weight is zero or lower.";
                }

                ActiveCandidate.EligibilityWeight = Adjusted;
                Decision.Candidates.Add(new AIDecisionCandidate(ActiveCandidate, BaseWeight, Delta, Adjusted, SuppressionReason, true, EffectiveUrgency(ActiveCandidate)));
            }

            foreach (AIBehavior ActiveBehavior in Forbidden)
            {
                Decision.Candidates.Add(new AIDecisionCandidate(ActiveBehavior, 0, 0, 0, "Forbidden by personality.", false));
            }

            return Decision;
        }

        int NeedSeverity(string GoalName)
        {
            int Need;
            int Threshold;
            switch (GoalName)
            {
                case EatGoal: Need = Hunger; Threshold = HungerBehaviorThreshold; break;

                case SleepGoal: Need = Sleep; Threshold = SleepBehaviorThreshold; break;

                case HygieneGoal: Need = Hygiene; Threshold = HygieneBehaviorThreshold; break;

                case BladderGoal: Need = Bladder; Threshold = BladderBehaviorThreshold; break;

                case SocialGoal: Need = Social; Threshold = SocialBehaviorThreshold; break;

                case "Fun": Need = Fun; Threshold = FunBehaviorThreshold; break;

                case "Comfort": Need = Comfort; Threshold = ComfortBehaviorThreshold; break;

                default: return 0;
            }

            return System.Math.Max(0, System.Math.Min(100, Need) - Threshold);
        }

        int EffectiveUrgency(AIBehavior Behavior)
        {
            return (int)System.Math.Min(int.MaxValue, (long)Behavior.Urgency + NeedSeverity(Behavior.GoalName));
        }

        bool IsOnlyCriticalOption(AIBehavior Behavior, List<AIBehavior> Candidates, Dictionary<AIBehavior, int> BaseWeights)
        {
            if (!IsCriticalGoal(Behavior.GoalName))
            {
                return false;
            }

            int Available = 0;
            foreach (AIBehavior ActiveCandidate in Candidates)
            {
                if (ActiveCandidate.GoalName == Behavior.GoalName && BaseWeights[ActiveCandidate] > 0)
                {
                    Available += 1;
                }
            }

            return Available == 1;
        }

        bool IsCriticalGoal(string GoalName)
        {
            if (GoalName == EatGoal && Hunger >= HungerBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == SleepGoal && Sleep >= SleepBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == HygieneGoal && Hygiene >= HygieneBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == BladderGoal && Bladder >= BladderBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == SocialGoal && Social >= SocialBehaviorThreshold)
            {
                return true;
            }

            return false;
        }

        int WeightDelta(string BehaviorName)
        {
            int Delta = 0;
            foreach (Personality ActivePersonality in ListPersonality)
            {
                foreach (PersonalityWeight ActiveWeight in ActivePersonality.ListWeightDelta)
                {
                    if (ActiveWeight.BehaviorName == BehaviorName)
                    {
                        Delta += ActiveWeight.Delta;
                    }
                }
            }

            return Delta;
        }

        int DurationAdjust()
        {
            int Adjust = 0;
            foreach (Personality ActivePersonality in ListPersonality)
            {
                Adjust += ActivePersonality.DurationAdjustSeconds;
            }

            return Adjust;
        }

        bool WaivesRealTimeBudget()
        {
            foreach (Personality ActivePersonality in ListPersonality)
            {
                if (ActivePersonality.WaiveRealTimeBudget)
                {
                    return true;
                }
            }

            return false;
        }

        bool MissesRealTimeWindow(AIBehavior Behavior)
        {
            if (CombatEncounter != null || !HasAffordableWindow || WaivesRealTimeBudget())
            {
                return false;
            }

            return EstimateDuration(Behavior) > AffordableSeconds;
        }

        bool MissesTurnPoints(AIBehavior Behavior)
        {
            if (!TurnBased)
            {
                return false;
            }

            int ActionPointsRemaining2;

            if (CombatEncounter == null)
            {
                ActionPointsRemaining2 = ActionPointsRemaining;
            }
            else
            {
                ActionPointsRemaining2 = ActionsLeft;
            }

            return BillActionCost(Behavior) > (ActionPointsRemaining2);
        }

        bool IsOnStack(AIBehavior Behavior)
        {
            foreach (AIObjective ActiveLevel in ListAIObjective)
            {
                if (ActiveLevel.ChosenBehavior == Behavior)
                {
                    return true;
                }
            }

            return false;
        }

    }
}
