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

        public void MarkTieSet(List<AIBehavior> ListTiedBehavior)
        {
            foreach (AIBehaviorEvaluation ConsideredBehavior in ListBehaviorEvaluation)
            {
                foreach (AIBehavior TiedBehavior in ListTiedBehavior)
                {
                    if (ConsideredBehavior.SourceBehavior == TiedBehavior)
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
            if (Character.SharedMapContex != null && Character.SharedMapContex.RootMapContainer != null && Character.SharedMapContex.RootMapContainer.DefersIdleGoalAI(Character))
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
            // A condition such as fleeing or confused leaves only the behavior it forces.
            string ForcedBehaviorName = ConditionRules.GetForcedBehaviorName(Character);
            if (ForcedBehaviorName.Length > 0)
            {
                for (int B = ListConsideredBehavior.Count - 1; B >= 0; B--)
                {
                    if (ListConsideredBehavior[B].BehaviorName != ForcedBehaviorName)
                    {
                        ListConsideredBehavior.RemoveAt(B);
                    }
                }
            }

            KeptSurroundings Surroundings = Character.Combat.CombatEncounter.Fight.AISurroundings;
            Surroundings.StartKeeping();
            AIDecisionTrace Decision = ScoreAIBehaviors(ListConsideredBehavior, "Combat action", ListForbidden);
            Surroundings.StopKeeping();
            LastAIDecision = Decision;
            return SelectBestAIBehavior(ListConsideredBehavior, Decision);
        }

        AIBehavior SelectBestAIBehavior(List<AIBehavior> ListBehaviorEvaluation, AIDecisionTrace Decision)
        {
            List<AIBehavior> ListBest = new List<AIBehavior>();
            int BestWeight = 0;
            int BestUrgency = 0;

            foreach (AIBehavior EvaluatedBehavior in ListBehaviorEvaluation)
            {
                if (EvaluatedBehavior.EligibilityWeight <= 0)
                {
                    continue;
                }

                if (EvaluatedBehavior.EligibilityWeight > BestWeight)
                {
                    ListBest.Clear();
                    ListBest.Add(EvaluatedBehavior);
                    BestWeight = EvaluatedBehavior.EligibilityWeight;
                    BestUrgency = EffectiveUrgency(EvaluatedBehavior);
                }
                else if (EvaluatedBehavior.EligibilityWeight == BestWeight && EffectiveUrgency(EvaluatedBehavior) > BestUrgency)
                {
                    ListBest.Clear();
                    ListBest.Add(EvaluatedBehavior);
                    BestUrgency = EffectiveUrgency(EvaluatedBehavior);
                }
                else if (EvaluatedBehavior.EligibilityWeight == BestWeight && EffectiveUrgency(EvaluatedBehavior) == BestUrgency)
                {
                    ListBest.Add(EvaluatedBehavior);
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

        // Picks the behavior that answers a sub-goal: the highest weight among the goal's behaviors, after the authored adjustment and the personality deltas.
        // The first listed keeps a tie, so a replan makes the same choice.
        public AIBehavior PickAIBehaviorForGoal(string GoalName)
        {
            List<AIBehavior> ListGoalBehavior = new List<AIBehavior>();
            List<AIBehavior> ListOwnBehavior;
            if (Character.AI.DicBehaviorsByGoal.TryGetValue(GoalName, out ListOwnBehavior))
            {
                ListGoalBehavior.AddRange(ListOwnBehavior);
            }

            foreach (AIBehavior ActiveGrantedBehavior in Character.AI.ListGrantedAutonomousBehaviors)
            {
                if (ActiveGrantedBehavior.GoalName == GoalName)
                {
                    ListGoalBehavior.Add(ActiveGrantedBehavior);
                }
            }

            AIBehavior PreferredBehavior = null;
            long HighestWeight = 0;
            foreach (AIBehavior ConsideredBehavior in ListGoalBehavior)
            {
                if (IsForbidden(ConsideredBehavior.BehaviorName))
                {
                    continue;
                }

                ConsideredBehavior.UpdatePrecondition(CharacterAI.PickEvent, Character.SharedMapContex.RootMapContainer);
                if (ConsideredBehavior.EligibilityWeight <= 0)
                {
                    continue;
                }

                long AdjustedWeight = (long)ConsideredBehavior.EligibilityWeight + ConsideredBehavior.WeightAdjustment + WeightDelta(ConsideredBehavior.BehaviorName);
                if (AdjustedWeight > HighestWeight)
                {
                    HighestWeight = AdjustedWeight;
                    PreferredBehavior = ConsideredBehavior;
                }
            }

            return PreferredBehavior;
        }

        public List<AIBehavior> AutonomousBehaviors(out List<AIBehavior> Forbidden)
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

        public AIDecisionTrace ScoreAIBehaviors(List<AIBehavior> ListBehaviorEvaluation, string DecisionType, List<AIBehavior> Forbidden)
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
                    long AdjustedWeight = (long)Weight + ConsideredBehavior.WeightAdjustment + ConsideredBehavior.NeedSeverity;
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
                if (MissesTurnPoints(ConsideredBehavior))
                {
                    Adjusted = 0;
                    SuppressionReason = "Exceeds remaining turn action points.";
                }
                else if (Adjusted == 0)
                {
                    SuppressionReason = "Weight is zero or lower.";
                }

                ConsideredBehavior.EligibilityWeight = Adjusted;
                Decision.ListBehaviorEvaluation.Add(new AIBehaviorEvaluation(ConsideredBehavior, BaseWeight, Delta, Adjusted, SuppressionReason, true, EffectiveUrgency(ConsideredBehavior)));
            }

            foreach (AIBehavior ForbiddenBehavior in Forbidden)
            {
                Decision.ListBehaviorEvaluation.Add(new AIBehaviorEvaluation(ForbiddenBehavior, 0, 0, 0, "Forbidden by personality.", false));
            }

            return Decision;
        }

        internal int EffectiveUrgency(AIBehavior Behavior)
        {
            return (int)System.Math.Min(int.MaxValue, (long)Behavior.Urgency + Behavior.NeedSeverity);
        }

        bool IsOnlyCriticalOption(AIBehavior Behavior, List<AIBehavior> ListBehaviorEvaluation, Dictionary<AIBehavior, int> BaseWeights)
        {
            if (!Behavior.AnswersCriticalNeed)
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

        bool MissesTurnPoints(AIBehavior Behavior)
        {
            if (!Character.AI.TurnBased)
            {
                return false;
            }

            int ActionPointsRemaining;

            if (Character.Combat.CombatEncounter == null)
            {
                ActionPointsRemaining = Character.AI.ActionPointsRemaining;
            }
            else
            {
                ActionPointsRemaining = Character.Combat.ActionsLeft;
                if (Behavior is OverworldCombatBehavior && (Character.Combat.CanSpendQuickenedStride(1) || Character.Combat.CanSpendQuickenedStrike()))
                {
                    ActionPointsRemaining++;
                }
            }

            return Character.AI.BillActionCost(Behavior) > ActionPointsRemaining;
        }

        internal bool IsBehaviorAlreadyQueued(AIBehavior Behavior)
        {
            foreach (AIObjective ActiveObjective in Character.Orders.ListAIObjective)
            {
                if (ActiveObjective.ChosenBehavior == Behavior)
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
            return AutonomousBehaviors(out ListForbidden).Contains(Behavior);
        }
    }
}
