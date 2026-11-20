using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed partial class DungeonCharacterMind
    {
        bool PositionPlanCurrent;
        int PositionWeight;
        Vector3 PositionGoal;
        readonly List<Point> PositionPath;
        SpellCard RememberedPositionSpell;
        PlayerCharacter RememberedPositionTarget;

        internal int SpellPositionWeight()
        {
            if (PositionPlanCurrent)
            {
                return PositionWeight;
            }

            PositionPlanCurrent = true;
            PositionWeight = 0;
            PositionPath.Clear();
            if (Target == null || WindingUp || Owner.SwingRemaining > 0d || !AbleToFight(Owner) || !Owner.AISelection.HasDungeonSpellCapability())
            {
                return 0;
            }

            if (!Visible(Target))
            {
                if (RememberedPositionTarget == Target && PositionSpellAvailable(RememberedPositionSpell))
                {
                    PositionGoal = LastSeenPosition;
                    PositionWeight = 50;
                }

                return PositionWeight;
            }

            if (!Hostile(Target) || !AbleToFight(Target))
            {
                return 0;
            }

            CombatSpellUtility Utility = KnownSpellUtility(out Skirmish Known);
            CombatTaste Taste = FightStand.TasteOf(Owner);
            bool KeepDistance = Taste == CombatTaste.Snipe || Taste == CombatTaste.Hide;
            if (ChooseSpell(out SpellCard ReadySpell, out PlayerCharacter ReadyTarget) && ReadyTarget != null && !Hostile(ReadyTarget))
            {
                return 0;
            }

            List<PreparedSpellCast> ListSpells = new List<PreparedSpellCast>();
            List<SpellCard> ListCards = new List<SpellCard>();
            float Distance = Vector3.Distance(Owner.Position, Target.Position);
            bool StrikeAvailable = InReach(Target) && Owner.AISelection.HasEligibleDungeonMelee();
            foreach (SpellCard ActiveCard in Owner.Combat.CombatSpellLoadout)
            {
                if (PrepareSpell(Target, ActiveCard, out Skirmish Field, out PreparedSpellCast Prepared, out string Result, Target.Position))
                {
                    float Value = Utility.ScoreSpellTarget(Owner, ActiveCard, Target, Prepared.Roll, true, Taste, 0f, Owner.Position, false);
                    float RequiredValueAdjustment;

                    if (StrikeAvailable)
                    {
                        RequiredValueAdjustment = CombatSpellUtility.StrikeValueForActions(Owner, Target, ActiveCard.Actions);
                    }
                    else
                    {
                        RequiredValueAdjustment = 0f;
                    }

                    float RequiredValueAdjustment2;

                    if (ActiveCard.Cantrip)
                    {
                        RequiredValueAdjustment2 = 0.25f;
                    }
                    else
                    {
                        RequiredValueAdjustment2 = 2f;
                    }

                    float RequiredValue = (RequiredValueAdjustment) + (RequiredValueAdjustment2);
                    if (Value > RequiredValue)
                    {
                        RememberedPositionSpell = ActiveCard;
                        RememberedPositionTarget = Target;
                    }

                    float Range;
                    if (Prepared.RangeFeet > 0f)
                    {
                        Range = PracticeMath.ToUnits(Prepared.RangeFeet);
                    }
                    else
                    {
                        Range = float.PositiveInfinity;
                    }
                    float Minimum = Math.Min(Range * 0.5f, DungeonView.Cell * 2f);
                    if (Distance > Range || KeepDistance && Distance < Minimum - 8f)
                    {
                        ListSpells.Add(Prepared);
                        ListCards.Add(ActiveCard);
                    }
                }
            }

            if (ListSpells.Count == 0)
            {
                return 0;
            }

            Point Start = new Point((int)Math.Floor(Owner.Position.X / DungeonView.Cell), (int)Math.Floor(Owner.Position.Y / DungeonView.Cell));
            Dictionary<Point, Point> DicPrevious = new Dictionary<Point, Point> { { Start, Start } };
            Dictionary<Point, int> DicDepth = new Dictionary<Point, int> { { Start, 0 } };
            Queue<Point> Pending = new Queue<Point>();
            Pending.Enqueue(Start);
            Point[] ArrayOffsets = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
            float Clearance = KnownThreatClearance(Owner.Position, Known.Bodies);
            float BestScore = 0f;
            Point Best = Start;
            while (Pending.Count > 0)
            {
                Point Current = Pending.Dequeue();
                Vector3 At;
                if (Current == Start)
                {
                    At = Owner.Position;
                }
                else
                {
                    At = CellPosition(Current);
                }
                for (int S = 0; S < ListSpells.Count; S++)
                {
                    PreparedSpellCast Prepared = ListSpells[S];
                    SpellCard Card = ListCards[S];
                    float Range;
                    if (Prepared.RangeFeet > 0f)
                    {
                        Range = PracticeMath.ToUnits(Prepared.RangeFeet);
                    }
                    else
                    {
                        Range = float.PositiveInfinity;
                    }
                    float Minimum = Math.Min(Range * 0.5f, DungeonView.Cell * 2f);
                    bool Retreat = KeepDistance && Distance < Minimum - 8f;
                    bool Approach = Distance > Range;
                    if (Current == Start || (!Retreat && !Approach) || !HasLineOfSight(Floor, At, Target.Position))
                    {
                        continue;
                    }

                    float CandidateDistance = Vector3.Distance(At, Target.Position);
                    float CandidateClearance = KnownThreatClearance(At, Known.Bodies);
                    float Improvement;
                    if (Retreat)
                    {
                        Improvement = Math.Min(Minimum, CandidateClearance) - Math.Min(Minimum, Clearance);
                    }
                    else
                    {
                        Improvement = Distance - Math.Max(Range * 0.85f, CandidateDistance);
                    }
                    if (Retreat && (CandidateDistance > Range || CandidateClearance < Clearance) || CandidateClearance < PhysicsManager.CharacterRadius * 2f + 2f || Improvement < 4f)
                    {
                        continue;
                    }

                    float Score = Improvement - DicDepth[Current];
                    if (Score > BestScore)
                    {
                        float Value = Utility.ScoreSpellTarget(Owner, Card, Target, Prepared.Roll, true, Taste, 0f, At, false);
                        float RequiredValueAdjustment3;

                        if (StrikeAvailable)
                        {
                            RequiredValueAdjustment3 = CombatSpellUtility.StrikeValueForActions(Owner, Target, Card.Actions);
                        }
                        else
                        {
                            RequiredValueAdjustment3 = 0f;
                        }

                        float RequiredValueAdjustment4;

                        if (Card.Cantrip)
                        {
                            RequiredValueAdjustment4 = 0.25f;
                        }
                        else
                        {
                            RequiredValueAdjustment4 = 2f;
                        }

                        float RequiredValue = (RequiredValueAdjustment3) + (RequiredValueAdjustment4);
                        if (Value <= RequiredValue)
                        {
                            continue;
                        }

                        BestScore = Score;
                        Best = Current;
                        if (Retreat)
                        {
                            PositionWeight = 70;
                        }
                        else
                        {
                            PositionWeight = 50;
                        }
                        RememberedPositionSpell = Card;
                        RememberedPositionTarget = Target;
                    }
                }

                if (DicDepth[Current] >= 4)
                {
                    continue;
                }

                foreach (Point ActiveOffset in ArrayOffsets)
                {
                    Point Next = new Point(Current.X + ActiveOffset.X, Current.Y + ActiveOffset.Y);
                    Vector3 End = CellPosition(Next);
                    if (DicPrevious.ContainsKey(Next) || !DungeonObjects.CanCross(Floor, Floor.At(Current.X, Current.Y), Floor.At(Next.X, Next.Y))
                        || Vector3.DistanceSquared(Owner.Position, End) > Owner.AI.PerceptionRadius * Owner.AI.PerceptionRadius || !HasLineOfSight(Floor, Owner.Position, End)
                        || Run.BodyMoveFraction(Floor, Owner, At, End) < 1f)
                    {
                        continue;
                    }

                    DicPrevious.Add(Next, Current);
                    DicDepth.Add(Next, DicDepth[Current] + 1);
                    Pending.Enqueue(Next);
                }
            }

            if (PositionWeight > 0)
            {
                PositionGoal = CellPosition(Best);
                while (Best != Start)
                {
                    PositionPath.Add(Best);
                    Best = DicPrevious[Best];
                }

                PositionPath.Reverse();
            }

            return PositionWeight;
        }

        bool PositionSpellAvailable(SpellCard Card)
        {
            return Card != null && Owner.Combat.CombatSpellLoadout.Contains(Card) && (Card.Cantrip || Card.BaseRank >= 0 && Card.BaseRank < Owner.Combat.Slots.Length && Owner.Combat.Slots[Card.BaseRank] > 0);
        }

        float KnownThreatClearance(Vector3 Position, List<PlayerCharacter> Known)
        {
            float Clearance = float.PositiveInfinity;
            foreach (PlayerCharacter ActiveBody in Known)
            {
                if (Hostile(ActiveBody) && AbleToFight(ActiveBody))
                {
                    Clearance = Math.Min(Clearance, Vector3.Distance(Position, ActiveBody.Position));
                }
            }

            return Clearance;
        }

        internal bool PositionForSpell(GameTime Time)
        {
            if (Target == null || !Owner.AISelection.HasDungeonSpellCapability() || !PositionSpellAvailable(RememberedPositionSpell))
            {
                Owner.Movement.MovementSpeed = Vector3.Zero;
                Owner.Animation.PlayClip("Idle");
                return false;
            }

            if (WindingUp || Owner.SwingRemaining > 0d)
            {
                return true;
            }

            bool SpellPositionWeightCondition = SpellPositionWeight() == 0;

            if (!SpellPositionWeightCondition)
            {
                AIObjective Combat2 = Combat;
                int? EligibilityWeight2 = null;
                if (Combat2 != null)
                {
                    AIBehavior ChosenBehavior2 = Combat2.ChosenBehavior;
                    int? EligibilityWeight3 = null;
                    if (ChosenBehavior2 != null)
                    {
                        EligibilityWeight3 = ChosenBehavior2.EligibilityWeight;
                    }
            
                    EligibilityWeight2 = EligibilityWeight3;
                }
            
                SpellPositionWeightCondition = EligibilityWeight2 <= 0;
            }

            if (SpellPositionWeightCondition)
            {
                Owner.Movement.MovementSpeed = Vector3.Zero;
                Owner.Animation.PlayClip("Idle");
                return false;
            }

            if (!Visible(Target))
            {
                if (!MoveToward(LastSeenPosition, 2f, Time))
                {
                    ForgetTarget();
                    return false;
                }

                return true;
            }

            Point Goal = new Point((int)Math.Floor(PositionGoal.X / DungeonView.Cell), (int)Math.Floor(PositionGoal.Y / DungeonView.Cell));
            if (RouteGoal != Goal || RouteFailed)
            {
                Route.Clear();
                Route.AddRange(PositionPath);
                RouteGoal = Goal;
                RouteIndex = 0;
                RouteFailed = false;
            }

            return MoveToward(PositionGoal, 1f, Time);
        }
    }

    public abstract class DungeonSpellPositionBehaviorBase : DungeonBehavior
    {
        protected DungeonSpellPositionBehaviorBase()
            : base("Fight", "Dungeon Spell Position")
        {
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            LifeSimCharacterParams Params2 = Params;

            int? SpellPositionWeight2 = null;

            if (Params2 != null)
            {
                PlayerCharacter Owner2 = Params2.Owner;
                int? SpellPositionWeight3 = null;
                if (Owner2 != null)
                {
                    DungeonCharacterMind DungeonMind2 = Owner2.DungeonMind;
                    int? SpellPositionWeight4 = null;
                    if (DungeonMind2 != null)
                    {
                        SpellPositionWeight4 = DungeonMind2.SpellPositionWeight();
                    }
            
                    SpellPositionWeight3 = SpellPositionWeight4;
                }
            
                SpellPositionWeight2 = SpellPositionWeight3;
            }

            int? SpellPositionWeight5 = SpellPositionWeight2;

            if (SpellPositionWeight5 != null)
            {
                EligibilityWeight = SpellPositionWeight5.Value;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            LifeSimCharacterParams Params3 = Params;

            int? SpellPositionWeight6 = null;

            if (Params3 != null)
            {
                PlayerCharacter Owner3 = Params3.Owner;
                int? SpellPositionWeight7 = null;
                if (Owner3 != null)
                {
                    DungeonCharacterMind DungeonMind3 = Owner3.DungeonMind;
                    int? SpellPositionWeight8 = null;
                    if (DungeonMind3 != null)
                    {
                        SpellPositionWeight8 = DungeonMind3.SpellPositionWeight();
                    }
            
                    SpellPositionWeight7 = SpellPositionWeight8;
                }
            
                SpellPositionWeight6 = SpellPositionWeight7;
            }

            if (SpellPositionWeight6 > 0)
            {
                return new List<AutomatedAction>
                {
                    new DungeonSpellPositionStep(Params.Owner)
                };
            }
            else
            {
                return new List<AutomatedAction>();
            }
        }
    }

    sealed class DungeonSpellPositionStep : LifeSimStep
    {
        public DungeonSpellPositionStep(PlayerCharacter Owner)
            : base("Dungeon Spell Position", Owner, 0d)
        {
        }

        public override bool Update(GameTime gameTime)
        {
            return (Owner.DungeonMind != null && Owner.DungeonMind.PositionForSpell(gameTime) == true);
        }

        protected override AutomatedAction Copy()
        {
            return new DungeonSpellPositionStep(Owner);
        }
    }
}
