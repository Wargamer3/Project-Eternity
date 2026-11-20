using System;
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
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class AIBehaviorEvaluation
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

        public AIBehaviorEvaluation(AIBehavior Behavior, int BaseWeight, int PersonalityDelta, int FinalWeight, string SuppressionReason, bool WasEvaluated, int? EffectiveUrgency = null)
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
        public readonly List<AIBehaviorEvaluation> ListBehaviorEvaluation;
        public string ChosenBehaviorName;
        public string Outcome;

        public AIDecisionTrace(string DecisionType)
        {
            ListBehaviorEvaluation = new List<AIBehaviorEvaluation>();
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
            foreach (AIBehaviorEvaluation ConsideredBehavior in ListBehaviorEvaluation)
            {
                if (Behavior != null && ConsideredBehavior.SourceBehavior == Behavior)
                {
                    ConsideredBehavior.Selected = true;
                }
            }
        }

        public void MarkTieSet(List<AIBehavior> TieSet)
        {
            foreach (AIBehaviorEvaluation ConsideredBehavior in ListBehaviorEvaluation)
            {
                foreach (AIBehavior ActiveTiedBehavior in TieSet)
                {
                    if (ConsideredBehavior.SourceBehavior == ActiveTiedBehavior)
                    {
                        ConsideredBehavior.InSelectionTieSet = true;
                        break;
                    }
                }
            }
        }
    }

    public sealed class CharacterAISelection
    {
        private readonly PlayerCharacter Character;

        public AIDecisionTrace LastAIDecision { get; internal set; }

        internal CharacterAISelection(PlayerCharacter Character)
        {
            this.Character = Character;

        }

        internal void PickIdleAIGoal(GameTime gameTime)
        {
            if (Character.Combat.InPractice)
            {
                return;
            }

            if (Character.AI.AITimer > 0)
            {
                Character.AI.AITimer -= gameTime.ElapsedGameTime.TotalSeconds;
                if (Character.AI.AITimer > 0)
                {
                    return;
                }

                Character.AI.AITimer = 0;
            }

            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListConsideredBehavior = AutonomousBehaviors(out ListForbidden);
            Character.Orders.FurnitureUnavailable = false;
            AIDecisionTrace Decision = ScoreAIBehaviors(ListConsideredBehavior, "Idle goal", ListForbidden);
            LastAIDecision = Decision;

            AIBehavior Chosen = SelectBestAIBehavior(ListConsideredBehavior, Decision);
            if (Chosen == null)
            {
                if (Character.Orders.FurnitureUnavailable)
                {
                    Character.AI.AITimer = 1d;
                }
                else
                {
                    Character.AI.AITimer = CharacterAI.IdleRetrySeconds;
                }
                NavMapGameManager Manager = Character.SharedMapContex.RootMapContainer;
                if (Character.AI.AIProfile == null && Manager != null && !TownLife.Riding(Character))
                {
                    HouseholdMind.Act(Character, Manager.Home, Character.SimHour);
                    if (Character.Orders.TopObjective() != null || Character.Life.Away.Busy)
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
            Character.Orders.CommitBottom(Bottom);

            if (Character.AI.TurnBased)
            {
                Character.AI.ActionPointsRemaining -= Character.AI.BillActionCost(Chosen);
            }
        }

        internal AIBehavior PickAICombatBehavior()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListConsideredBehavior = AutonomousBehaviors(out ListForbidden);
            ListConsideredBehavior.RemoveAll(ActiveBehavior => !(ActiveBehavior is OverworldCombatBehavior));
            ListForbidden.RemoveAll(ActiveBehavior => !(ActiveBehavior is OverworldCombatBehavior));
            AIDecisionTrace Decision = ScoreAIBehaviors(ListConsideredBehavior, "Combat action", ListForbidden);
            LastAIDecision = Decision;
            return SelectBestAIBehavior(ListConsideredBehavior, Decision);
        }

        internal bool HasEligibleCombatStrike()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListConsideredBehavior = AutonomousBehaviors(out ListForbidden);
            ListConsideredBehavior.RemoveAll(ActiveBehavior => !(ActiveBehavior is OverworldCombatBehavior CombatBehavior) || CombatBehavior.CombatAction != OverworldCombatAction.Strike);
            ScoreAIBehaviors(ListConsideredBehavior, "Strike opportunity", new List<AIBehavior>());
            return ListConsideredBehavior.Exists(ActiveBehavior => ActiveBehavior.EligibilityWeight > 0);
        }

        AIBehavior SelectBestAIBehavior(List<AIBehavior> ListBehaviorEvaluation, AIDecisionTrace Decision)
        {
            List<AIBehavior> ListBest = new List<AIBehavior>();
            int BestWeight = 0;
            int BestUrgency = 0;

            foreach (AIBehavior ConsideredBehavior in ListBehaviorEvaluation)
            {
                if (ConsideredBehavior.EligibilityWeight <= 0)
                {
                    continue;
                }

                if (ConsideredBehavior.EligibilityWeight > BestWeight)
                {
                    ListBest.Clear();
                    ListBest.Add(ConsideredBehavior);
                    BestWeight = ConsideredBehavior.EligibilityWeight;
                    BestUrgency = EffectiveUrgency(ConsideredBehavior);
                }
                else if (ConsideredBehavior.EligibilityWeight == BestWeight && EffectiveUrgency(ConsideredBehavior) > BestUrgency)
                {
                    ListBest.Clear();
                    ListBest.Add(ConsideredBehavior);
                    BestUrgency = EffectiveUrgency(ConsideredBehavior);
                }
                else if (ConsideredBehavior.EligibilityWeight == BestWeight && EffectiveUrgency(ConsideredBehavior) == BestUrgency)
                {
                    ListBest.Add(ConsideredBehavior);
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

        internal List<AIBehavior> AutonomousBehaviors(out List<AIBehavior> Forbidden)
        {
            AcceptGrants();

            List<AIBehavior> ListCandidate = new List<AIBehavior>();
            Forbidden = new List<AIBehavior>();
            foreach (KeyValuePair<string, List<AIBehavior>> ActiveGoal in Character.AI.DicBehaviorsByGoal)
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

            foreach (AIBehavior ActiveGrantedBehavior in Character.AI.ListGrantedAutonomousBehaviors)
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
            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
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

            Character.AI.ListGrantedAutonomousBehaviors.RemoveAll(ActiveBehavior => !Desired.Contains(ActiveBehavior.BehaviorName) || Character.AI.HasBehavior(ActiveBehavior.BehaviorName));

            foreach (string GrantedName in Desired)
            {
                if (!HasBehaviorNamed(GrantedName))
                {
                    LifeSimBehavior GrantedBehavior = (LifeSimBehavior)LifeSimCharacterParams.DicBehaviorPrototypeByName[GrantedName].Copy();
                    GrantedBehavior.Init(Character.SharedMapContex);
                    Character.AI.ListGrantedAutonomousBehaviors.Add(GrantedBehavior);
                }
            }
        }

        bool HasBehaviorNamed(string BehaviorName)
        {
            foreach (KeyValuePair<string, List<AIBehavior>> ActiveGoal in Character.AI.DicBehaviorsByGoal)
            {
                foreach (AIBehavior ActiveBehavior in ActiveGoal.Value)
                {
                    if (ActiveBehavior.BehaviorName == BehaviorName)
                    {
                        return true;
                    }
                }
            }

            foreach (AIBehavior ActiveGrantedBehavior in Character.AI.ListGrantedAutonomousBehaviors)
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
            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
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

        internal AIDecisionTrace ScoreAIBehaviors(List<AIBehavior> ListBehaviorEvaluation, string DecisionType, List<AIBehavior> Forbidden)
        {
            AIDecisionTrace Decision = new AIDecisionTrace(DecisionType);
            Dictionary<AIBehavior, int> DicBaseWeights = new Dictionary<AIBehavior, int>();
            Dictionary<AIBehavior, int> DicEligibleWeights = new Dictionary<AIBehavior, int>();
            foreach (AIBehavior ConsideredBehavior in ListBehaviorEvaluation)
            {
                ConsideredBehavior.UpdatePrecondition(CharacterAI.PickEvent, Character.SharedMapContex.RootMapContainer);
                int Weight = ConsideredBehavior.EligibilityWeight;
                DicEligibleWeights.Add(ConsideredBehavior, Weight);
                if (Weight > 0)
                {
                    long AdjustedWeight = (long)Weight + ConsideredBehavior.WeightAdjustment + NeedSeverity(ConsideredBehavior.GoalName);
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

                DicBaseWeights.Add(ConsideredBehavior, Weight);
            }

            foreach (AIBehavior ConsideredBehavior in ListBehaviorEvaluation)
            {
                int BaseWeight = DicBaseWeights[ConsideredBehavior];
                int Delta = WeightDelta(ConsideredBehavior.BehaviorName);
                int Adjusted = 0;
                if (DicEligibleWeights[ConsideredBehavior] > 0)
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

                bool CriticalOverride = Adjusted == 0 && DicEligibleWeights[ConsideredBehavior] > 0 && IsOnlyCriticalOption(ConsideredBehavior, ListBehaviorEvaluation, DicEligibleWeights);
                if (CriticalOverride)
                {
                    Adjusted = 1;
                }

                string SuppressionReason = string.Empty;
                bool MissedRealTimeWindow = MissesRealTimeWindow(ConsideredBehavior);
                bool MissedTurnPoints = MissesTurnPoints(ConsideredBehavior);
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

                ConsideredBehavior.EligibilityWeight = Adjusted;
                Decision.ListBehaviorEvaluation.Add(new AIBehaviorEvaluation(ConsideredBehavior, BaseWeight, Delta, Adjusted, SuppressionReason, true, EffectiveUrgency(ConsideredBehavior)));
            }

            foreach (AIBehavior ActiveBehavior in Forbidden)
            {
                Decision.ListBehaviorEvaluation.Add(new AIBehaviorEvaluation(ActiveBehavior, 0, 0, 0, "Forbidden by personality.", false));
            }

            return Decision;
        }

        int NeedSeverity(string GoalName)
        {
            int Need;
            int Threshold;
            switch (GoalName)
            {
                case CharacterAI.EatGoal: Need = Character.Hunger; Threshold = Character.AI.HungerBehaviorThreshold; break;

                case CharacterAI.SleepGoal: Need = Character.Sleep; Threshold = Character.AI.SleepBehaviorThreshold; break;

                case CharacterAI.HygieneGoal: Need = Character.Hygiene; Threshold = Character.AI.HygieneBehaviorThreshold; break;

                case CharacterAI.BladderGoal: Need = Character.Bladder; Threshold = Character.AI.BladderBehaviorThreshold; break;

                case CharacterAI.SocialGoal: Need = Character.Social; Threshold = Character.AI.SocialBehaviorThreshold; break;

                case "Fun": Need = Character.Fun; Threshold = Character.AI.FunBehaviorThreshold; break;

                case "Comfort": Need = Character.Comfort; Threshold = Character.AI.ComfortBehaviorThreshold; break;

                default: return 0;
            }

            return System.Math.Max(0, System.Math.Min(100, Need) - Threshold);
        }

        internal int EffectiveUrgency(AIBehavior Behavior)
        {
            return (int)System.Math.Min(int.MaxValue, (long)Behavior.Urgency + NeedSeverity(Behavior.GoalName));
        }

        bool IsOnlyCriticalOption(AIBehavior Behavior, List<AIBehavior> ListBehaviorEvaluation, Dictionary<AIBehavior, int> BaseWeights)
        {
            if (!IsCriticalGoal(Behavior.GoalName))
            {
                return false;
            }

            int Available = 0;
            foreach (AIBehavior ConsideredBehavior in ListBehaviorEvaluation)
            {
                if (ConsideredBehavior.GoalName == Behavior.GoalName && BaseWeights[ConsideredBehavior] > 0)
                {
                    Available += 1;
                }
            }

            return Available == 1;
        }

        bool IsCriticalGoal(string GoalName)
        {
            if (GoalName == CharacterAI.EatGoal && Character.Hunger >= Character.AI.HungerBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == CharacterAI.SleepGoal && Character.Sleep >= Character.AI.SleepBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == CharacterAI.HygieneGoal && Character.Hygiene >= Character.AI.HygieneBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == CharacterAI.BladderGoal && Character.Bladder >= Character.AI.BladderBehaviorThreshold)
            {
                return true;
            }

            if (GoalName == CharacterAI.SocialGoal && Character.Social >= Character.AI.SocialBehaviorThreshold)
            {
                return true;
            }

            return false;
        }

        int WeightDelta(string BehaviorName)
        {
            int Delta = 0;
            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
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

        internal int DurationAdjust()
        {
            int Adjust = 0;
            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
            {
                Adjust += ActivePersonality.DurationAdjustSeconds;
            }

            return Adjust;
        }

        internal bool WaivesRealTimeBudget()
        {
            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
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
            if (Character.Combat.CombatEncounter != null || !Character.AI.HasAffordableWindow || WaivesRealTimeBudget())
            {
                return false;
            }

            return Character.AI.EstimateDuration(Behavior) > Character.AI.AffordableSeconds;
        }

        bool MissesTurnPoints(AIBehavior Behavior)
        {
            if (!Character.AI.TurnBased)
            {
                return false;
            }

            int ActionPointsRemaining2;

            if (Character.Combat.CombatEncounter == null)
            {
                ActionPointsRemaining2 = Character.AI.ActionPointsRemaining;
            }
            else
            {
                ActionPointsRemaining2 = Character.Combat.ActionsLeft;
            }

            return Character.AI.BillActionCost(Behavior) > (ActionPointsRemaining2);
        }

        internal bool IsBehaviorAlreadyQueued(AIBehavior Behavior)
        {
            foreach (AIObjective ActiveLevel in Character.Orders.ListAIObjective)
            {
                if (ActiveLevel.ChosenBehavior == Behavior)
                {
                    return true;
                }
            }

            return false;
        }

        internal AIBehavior PickAIDungeonBehavior()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListConsideredBehavior = AutonomousBehaviors(out ListForbidden);
            ListConsideredBehavior.RemoveAll(ActiveBehavior => !(ActiveBehavior is DungeonBehavior));
            ListForbidden.RemoveAll(ActiveBehavior => !(ActiveBehavior is DungeonBehavior));
            AIDecisionTrace Decision = ScoreAIBehaviors(ListConsideredBehavior, "Dungeon action", ListForbidden);
            LastAIDecision = Decision;
            return SelectBestAIBehavior(ListConsideredBehavior, Decision);
        }

        internal bool CanUseDungeonCombatBehavior(AIBehavior Behavior)
        {
            List<AIBehavior> ListForbidden;
            return AutonomousBehaviors(out ListForbidden).Contains(Behavior) && (!(Behavior is DungeonSpellPositionBehaviorBase) || HasDungeonSpellCapability());
        }

        internal bool HasDungeonSpellCapability()
        {
            List<AIBehavior> ListForbidden;
            return AutonomousBehaviors(out ListForbidden).Exists(ActiveBehavior => ActiveBehavior is DungeonSpellBehaviorBase
                && (long)DungeonSpellBehaviorBase.CastingWeight + ActiveBehavior.WeightAdjustment + WeightDelta(ActiveBehavior.BehaviorName) > 0 && !MissesRealTimeWindow(ActiveBehavior)
                && !MissesTurnPoints(ActiveBehavior));
        }

        internal bool HasEligibleDungeonMelee()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListConsideredBehavior = AutonomousBehaviors(out ListForbidden);
            ListConsideredBehavior.RemoveAll(ActiveBehavior => !(ActiveBehavior is DungeonMeleeBehaviorBase));
            ScoreAIBehaviors(ListConsideredBehavior, "Dungeon melee opportunity", new List<AIBehavior>());
            return ListConsideredBehavior.Exists(ActiveBehavior => ActiveBehavior.EligibilityWeight > 0);
        }
    }
}
