using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the AI fights with its body in an action fight. What it does, and on whom, comes from the behaviors of the combatant and their weights (CharacterAISelection), one
    // decision at a time. How it does it is here: it comes within reach of its foe, waits for an opening, announces its blow, strikes, and moves around its foe until its next
    // decision. Everything else a behavior plans, as a spell, a shot or a grapple, is played by the rules of the encounter.
    public sealed class ActionBrain
    {
        // What the last decision asks of the body, until it is done.
        private enum BodyOrders { None, Strike, Approach, Walk, Guard, Wait, CloseIn }

        private const double ShortestPauseSeconds = 1.1d;
        private const double PauseSpanSeconds = 1d;
        // One thrown off its balance answers this soon once it found it again.
        private const double AnswerSeconds = .2d;
        // How long it rests for each action its plan spent, less the time the plan took.
        private const double RestSecondsPerAction = 1.3d;
        private const double ShortestRestSeconds = .3d;
        // It found nothing to do: it looks again after this long.
        private const double IdleSeconds = .8d;
        // How long it takes to see that the ground under it is about to go off.
        private const double ShortestNoticeSeconds = .3d;
        private const double NoticeSpanSeconds = .35d;
        // The fight changes while it carries out what it decided: it decides again after this long.
        private const double LongestOrderSeconds = 2d;
        // It starts thinking again when something kept it from it for this long.
        private const double LongestThoughtGap = .4d;
        // How long it keeps its guard up.
        private const double ShortestGuardSeconds = .9d;
        private const double GuardSpanSeconds = .9d;
        // An order over this soon led nowhere: it stands where it wanted to go, and what it wanted there is still out of its reach.
        private const double EmptyOrderSeconds = .15d;
        // An attack is announced long enough to be answered. A heavy one shows longer.
        private const double AnnounceSeconds = .55d;
        private const double HeavyAnnounceSeconds = .8d;
        // It follows its foe with its eyes for this part of the announcement, then its aim stays: that is when to dodge.
        private const float AimedShare = .7f;
        private const double ShortestCircleSeconds = 1.2d;
        private const float CircleDegrees = 35f;
        // One on its way behind its foe goes on around it without a pause.
        private const double FlankSeconds = .4d;
        // How long it looks for a way behind its foe before it strikes from where it is.
        private const double LongestFlankSeconds = 1.2d;
        // How much farther from its foe it stays while others stand in front of it.
        private const float WaitMeters = 1.4f;
        // It stands in front of its foe within this many times its striking distance.
        private const float FrontShare = 1.4f;
        // How close to its reach it comes.
        private const float ReachShare = .7f;
        // The two bodies keep each other apart (ActionCombat): it stands a little farther than that, or it would push against its foe and never get there.
        private const float BodyRoomShare = 1.12f;
        // It is close enough within this many times that distance.
        private const float ReachedShare = 1.2f;
        private const float UnarmedReachFeet = 5f;
        private const float TurnRate = 6f;
        // A walk under way goes on while its foe stays this close to where it leads.
        private const float SamePlaceMeters = .5f;
        // A place this much farther from its foe than its attack reaches isn't one it goes to for its attack.
        private const float ApproachMeters = 1f;
        // Without a foe, one that goes with a player stays this close to it.
        private const float CompanyMeters = 5f;

        private readonly OverworldEncounter Encounter;
        private readonly ActionFighter Fighter;
        private readonly PlayerCharacter Combatant;
        private readonly ActionStand Stand;
        public readonly ActionThought Thought;
        private double SecondsSinceThought;
        private double PauseRemaining;
        private double CircleRemaining;
        // Which way it goes around its foe, 1 or -1.
        private float CircleSide;
        private bool WaitsForDecision;
        private BodyOrders BodyOrder;
        private double OrderRemaining;
        // The one it fights. Null before its first decision.
        private PlayerCharacter AITarget;
        // What it was told to strike with, and how.
        private Weapon StrikeWeapon;
        private StrikeChoice AIStrikeChoice;
        // Where it was told to go. The chunks are smaller than the rooms: it often gets there from another one than where it was told. Null before the first time.
        private FramedPoint OrderedPlace;
        // Where it goes for an approach, seen from its foe.
        private Vector3 PlaceFromFoe;
        // Where the walk under way leads. Null before the first one.
        private FramedPoint WalkPlace;
        // The order of its leader it last decided with. Null without one.
        private CombatOrder KnownOrder;
        private bool KeepsGuard;
        // It struck since its last decision, and stepped back for others to do it.
        private bool HasStruck;
        private bool IsSteppingBack;
        private bool IsPlaying;
        private double PlaySeconds;
        // The area about to go off it already thought about.
        private ActionAreaWarning KnownDanger;
        private bool IsDangerAnswered;
        private double NoticeRemaining;

        public ActionBrain(OverworldEncounter Encounter, ActionFighter Fighter, int Rank)
        {
            this.Encounter = Encounter;
            this.Fighter = Fighter;
            Combatant = Fighter.Combatant;
            CircleSide = 1f;
            if (Rank % 2 == 0)
            {
                CircleSide = -1f;
            }

            Stand = new ActionStand(Encounter, Combatant, CircleSide);
            Thought = new ActionThought();
            // They don't all strike at the same time.
            PauseRemaining = Rank % 4 * .35d;
        }

        public bool IsStrikingAt(PlayerCharacter Target)
        {
            return AITarget == Target && Fighter.IsAttacking();
        }

        public bool HasFoe()
        {
            return AITarget != null;
        }

        public bool IsFighting(PlayerCharacter Hostile)
        {
            return AITarget == Hostile;
        }

        // True when it stands in front of the foe or comes to strike it, instead of waiting for others to do it.
        public bool IsInFrontOf(PlayerCharacter Foe)
        {
            if (AITarget != Foe || BodyOrder == BodyOrders.Wait || HasStruck)
            {
                return false;
            }

            return BodyOrder == BodyOrders.Strike || BodyOrder == BodyOrders.CloseIn || Fighter.IsAttacking() || ActionArc.GetDistance(Combatant, Foe) <= GetStrikingDistance(StrikeWeapon) * FrontShare;
        }

        // A player takes the body, or leaves it: nothing the brain had in mind stays.
        public void Forget()
        {
            BodyOrder = BodyOrders.None;
            KeepsGuard = false;
            IsPlaying = false;
            WaitsForDecision = false;
            Thought.IsUnfinished = false;
            HasStruck = false;
            IsSteppingBack = false;
            PauseRemaining = IdleSeconds;
        }

        // Its leader just told it something: it thinks about it at once.
        public void HastenDecision()
        {
            PauseRemaining = 0d;
        }

        // A behavior strikes the target: the body does it, as soon as it finds an opening.
        public void OrderStrike(PlayerCharacter Target, Weapon AttackWeapon, StrikeChoice Choice)
        {
            AITarget = Target;
            StrikeWeapon = AttackWeapon;
            AIStrikeChoice = Choice;
            GiveOrder(BodyOrders.Strike);
        }

        // A behavior walks somewhere. Next to its foe, the body follows it there.
        public void OrderWalk(Vector3 Destination)
        {
            AITarget = ApproachAI.GetTarget(Combatant);
            OrderedPlace = new FramedPoint(CombatFrame.FrameOf(Combatant), Destination);
            if (AITarget == null)
            {
                GiveOrder(BodyOrders.Walk);
                return;
            }

            float Near;
            float Far;
            ApproachAI.GetStrikeBand(Combatant, out Near, out Far);
            Vector3 FromFoe = Destination - CombatFrame.PositionSeenBy(Combatant, AITarget);
            float LongestApproach = Math.Max(GetStrikingDistance(null), Far * PracticeMath.UnitsPerMeter) + ApproachMeters * PracticeMath.UnitsPerMeter;
            if (FromFoe.Length() > LongestApproach || FromFoe.Length() >= ActionArc.GetDistance(Combatant, AITarget))
            {
                GiveOrder(BodyOrders.Walk);
                return;
            }

            PlaceFromFoe = FromFoe;
            GiveOrder(BodyOrders.Approach);
        }

        // A behavior goes somewhere, whatever its foe does.
        public void OrderRun(Vector3 Destination)
        {
            OrderedPlace = new FramedPoint(CombatFrame.FrameOf(Combatant), Destination);
            GiveOrder(BodyOrders.Walk);
        }

        // A behavior keeps its guard up, facing the closest foe.
        public void OrderGuard()
        {
            AITarget = Encounter.Fight.NearestHostile(Combatant);
            GiveOrder(BodyOrders.Guard);
            OrderRemaining = ShortestGuardSeconds + RandomHelper.NextDouble() * GuardSpanSeconds;
        }

        // A behavior leaves the foe to the others until there is a place in front of it.
        public void OrderWait(PlayerCharacter Target)
        {
            AITarget = Target;
            GiveOrder(BodyOrders.Wait);
        }

        // A behavior goes to strike the foe from close, whatever its attack from afar.
        public void OrderCloseIn(PlayerCharacter Target)
        {
            AITarget = Target;
            GiveOrder(BodyOrders.CloseIn);
        }

        private void GiveOrder(BodyOrders NewOrder)
        {
            BodyOrder = NewOrder;
            OrderRemaining = LongestOrderSeconds;
        }

        public void Update(bool IsTickDue, GameTime gameTime)
        {
            double Seconds = gameTime.ElapsedGameTime.TotalSeconds;
            if (Fighter.Stage == ActionFighter.Stages.Announce && AITarget != null && Fighter.GetAnnouncedShare() < AimedShare)
            {
                Fighter.FacingYaw = ActionArc.GetYawTo(Combatant, AITarget);
            }

            NoticeRemaining -= Seconds;
            PauseRemaining -= Seconds;
            CircleRemaining -= Seconds;
            OrderRemaining -= Seconds;
            SecondsSinceThought += Seconds;
            if (Fighter.Stage == ActionFighter.Stages.Perform)
            {
                PlaySeconds += Seconds;
                return;
            }

            if (IsPlaying)
            {
                RestAfterPlan();
            }

            if (KeepsGuard && (BodyOrder != BodyOrders.Guard || Fighter.Stage != ActionFighter.Stages.Ready))
            {
                KeepsGuard = false;
                Fighter.HoldGuard(false);
            }

            if (Fighter.Stage == ActionFighter.Stages.Stagger)
            {
                PauseRemaining = Math.Min(PauseRemaining, AnswerSeconds);
            }

            if (Fighter.Stage != ActionFighter.Stages.Ready || !Fighter.CanAct())
            {
                Encounter.StopWalk(Combatant);
                return;
            }

            if (AITarget != null && !Encounter.IsMoving(Combatant))
            {
                ActionStep.Turn(Combatant, ActionArc.GetYawTo(Combatant, AITarget), TurnRate, Seconds);
            }

            if ((!IsTickDue && !WaitsForDecision) || Combatant.Combat.Prone)
            {
                return;
            }

            WaitsForDecision = Thought.IsUnfinished || IsDecisionDue();
            if (!WaitsForDecision)
            {
                CarryOut();
            }
            else if (Encounter.Action.TakeDecisionTurn(Combatant))
            {
                Decide(gameTime);
                WaitsForDecision = Thought.IsUnfinished;
                Encounter.Action.KeepDecisionTurn(Combatant, Thought.IsUnfinished);
            }
        }

        private bool IsDecisionDue()
        {
            if (Combatant.Combat.Tactics.GetOrder() != KnownOrder || NoticesDanger())
            {
                return true;
            }

            if (BodyOrder == BodyOrders.None)
            {
                return PauseRemaining <= 0d;
            }

            if (AITarget == null)
            {
                return OrderRemaining <= 0d || BodyOrder != BodyOrders.Walk;
            }

            return OrderRemaining <= 0d || AITarget.CurrentHP <= 0;
        }

        // True once it sees that the ground under it is about to go off, a moment after it was announced.
        private bool NoticesDanger()
        {
            ActionAreaWarning Danger = Encounter.Action.GetDanger(Combatant);
            if (Danger == null)
            {
                return false;
            }

            if (Danger != KnownDanger)
            {
                KnownDanger = Danger;
                NoticeRemaining = ShortestNoticeSeconds + RandomHelper.NextDouble() * NoticeSpanSeconds;
                IsDangerAnswered = false;
            }

            if (IsDangerAnswered || NoticeRemaining > 0d)
            {
                return false;
            }

            IsDangerAnswered = true;
            return true;
        }

        private void Think()
        {
            if (Thought.IsUnfinished && SecondsSinceThought < LongestThoughtGap)
            {
                Thought.GoOn(Encounter.Action.LongestThoughtMilliseconds);
            }
            else
            {
                Thought.Start(Encounter.Action.LongestThoughtMilliseconds);
            }

            SecondsSinceThought = 0d;
        }

        private void Decide(GameTime gameTime)
        {
            Think();
            BodyOrders UnfinishedOrder = BodyOrder;
            bool HadStruck = HasStruck;
            bool WasSteppingBack = IsSteppingBack;
            BodyOrder = BodyOrders.None;
            HasStruck = false;
            IsSteppingBack = false;
            KnownOrder = Combatant.Combat.Tactics.GetOrder();
            if (Encounter.Action.IsOnPlayersSide(Combatant))
            {
                Combatant.AI.JoinPartyFight();
            }

            bool HasPlan = Encounter.DecideInAction(Combatant, gameTime);
            if (Thought.IsUnfinished)
            {
                BodyOrder = UnfinishedOrder;
                HasStruck = HadStruck;
                IsSteppingBack = WasSteppingBack;
                return;
            }

            if (BodyOrder != BodyOrders.None)
            {
                CarryOut();
                return;
            }

            AITarget = ApproachAI.GetTarget(Combatant);
            if (Encounter.IsPerforming(Combatant))
            {
                IsPlaying = true;
                PlaySeconds = 0d;
                Fighter.PerformPlan(AITarget);
            }
            else if (HasPlan)
            {
                PlaySeconds = 0d;
                RestAfterPlan();
            }
            else
            {
                PauseRemaining = IdleSeconds;
                ReturnToPlayer();
            }
        }

        // With no foe near enough, it goes back to the player it fights with.
        private void ReturnToPlayer()
        {
            PlayerCharacter FollowedPlayer = Encounter.Action.Team.GetPlayerToFollow(Combatant);
            bool IsFreeToMove = Combatant.Combat.Tactics.Posture == CombatTactics.Postures.Free && Encounter.CanStride(Combatant);
            if (AITarget == null && FollowedPlayer != null && IsFreeToMove && ActionArc.GetDistance(Combatant, FollowedPlayer) > CompanyMeters * PracticeMath.UnitsPerMeter)
            {
                OrderRun(FightStand.FreePoint(Combatant, FollowedPlayer, CompanyMeters * .5f * PracticeMath.UnitsPerMeter));
            }
        }

        private void RestAfterPlan()
        {
            IsPlaying = false;
            int SpentActions = Math.Max(0, Encounter.GetActionsPerDecision(Combatant) - Combatant.Combat.ActionsLeft);
            // It only chose its foe: it goes on at once.
            if (SpentActions == 0)
            {
                PauseRemaining = ShortestRestSeconds;
                return;
            }

            PauseRemaining = Math.Max(ShortestRestSeconds, SpentActions * RestSecondsPerAction - PlaySeconds + RandomHelper.NextDouble() * PauseSpanSeconds);
        }

        private void CarryOut()
        {
            switch (BodyOrder)
            {
                case BodyOrders.Strike:
                    CarryOutStrike();
                    break;

                case BodyOrders.Approach:
                    CarryOutApproach();
                    break;

                case BodyOrders.Walk:
                    CarryOutWalk();
                    break;

                case BodyOrders.Guard:
                    CarryOutGuard();
                    break;

                case BodyOrders.Wait:
                    CarryOutWait();
                    break;

                case BodyOrders.CloseIn:
                    CarryOutCloseIn();
                    break;

                case BodyOrders.None:
                    RestBetweenBlows();
                    break;
            }
        }

        private void CarryOutStrike()
        {
            float StrikingDistance = GetStrikingDistance(StrikeWeapon);
            bool IsClose = ActionArc.IsWithinReach(Combatant, AITarget, StrikeWeapon) && ActionArc.GetDistance(Combatant, AITarget) <= StrikingDistance * ReachedShare;
            bool GoesBehind = OrderRemaining > LongestOrderSeconds - LongestFlankSeconds && Stand.WantsToFlank(AITarget);
            if (!IsClose || GoesBehind)
            {
                WalkTo(Stand.GetPlace(AITarget, StrikingDistance, 0f));
                return;
            }

            if (!Encounter.Action.Team.HasOpening(Combatant, AITarget))
            {
                MoveAround(0f);
                return;
            }

            // It turns to its foe on its feet.
            Encounter.StopWalk(Combatant);
            if (Encounter.IsMoving(Combatant) || !ActionArc.IsInFront(Combatant, AITarget, 90f))
            {
                return;
            }

            BodyOrder = BodyOrders.None;
            HasStruck = true;
            PauseRemaining = ShortestPauseSeconds + RandomHelper.NextDouble() * PauseSpanSeconds;
            Fighter.MoveOn();
            Fighter.StartAttack(StrikeWeapon, AIStrikeChoice, ActionArc.GetYawTo(Combatant, AITarget), GetAnnounceSeconds(StrikeWeapon));
        }

        // Once its attack reaches its foe, it decides what to do there.
        private void CarryOutApproach()
        {
            Weapon ApproachWeapon = Encounter.GetAIApproachWeapon(Combatant);
            float StrikingDistance = GetStrikingDistance(ApproachWeapon);
            bool IsClose = ActionArc.GetDistance(Combatant, AITarget) <= StrikingDistance * ReachedShare;
            if (IsClose || (!IsMeleeWeapon(ApproachWeapon) && Encounter.GetAIStrikeWeapon(Combatant, AITarget) != null))
            {
                FinishOrder();
            }
            else if (IsMeleeWeapon(ApproachWeapon))
            {
                WalkTo(Stand.GetPlace(AITarget, StrikingDistance, 0f));
            }
            else
            {
                WalkTo(CombatFrame.PositionSeenBy(Combatant, AITarget) + PlaceFromFoe);
            }
        }

        private void CarryOutWalk()
        {
            Vector3 Place = OrderedPlace.GetPointFor(Combatant);
            if (ApproachAI.IsAt(Combatant, Place))
            {
                FinishOrder();
            }
            else
            {
                WalkTo(Place);
            }
        }

        private void CarryOutCloseIn()
        {
            float StrikingDistance = GetStrikingDistance(ActionMoveset.GetWeapon(Combatant));
            if (ActionArc.GetDistance(Combatant, AITarget) <= StrikingDistance * ReachedShare)
            {
                FinishOrder();
            }
            else
            {
                WalkTo(Stand.GetPlace(AITarget, StrikingDistance, 0f));
            }
        }

        // Until others come to strike in its place, it stays there and keeps its foe busy.
        private void RestBetweenBlows()
        {
            if (HasStruck && !IsSteppingBack && !Encounter.Action.Team.HasPlace(Combatant, AITarget))
            {
                IsSteppingBack = true;
                CircleRemaining = 0d;
            }

            if (IsSteppingBack)
            {
                MoveAround(WaitMeters);
            }
            else
            {
                MoveAround(0f);
            }
        }

        // It goes around the others until one of them leaves it a place.
        private void CarryOutWait()
        {
            if (Encounter.Action.Team.HasPlace(Combatant, AITarget))
            {
                FinishOrder();
            }
            else
            {
                MoveAround(WaitMeters);
            }
        }

        // It stands behind its guard until the time is up, or its foe is gone.
        private void CarryOutGuard()
        {
            Encounter.StopWalk(Combatant);
            KeepsGuard = true;
            Fighter.HoldGuard(true);
        }

        private void FinishOrder()
        {
            BodyOrder = BodyOrders.None;
            if (LongestOrderSeconds - OrderRemaining < EmptyOrderSeconds)
            {
                PauseRemaining = IdleSeconds;
                return;
            }

            PauseRemaining = 0d;
            WaitsForDecision = true;
        }

        // It waits for its next decision on its feet, unless its posture keeps it somewhere. AddedMeters: how much farther from its foe than where it strikes from.
        private void MoveAround(float AddedMeters)
        {
            CombatTactics.Postures Posture = Combatant.Combat.Tactics.Posture;
            bool IsFreeToMove = Posture == CombatTactics.Postures.Free || Posture == CombatTactics.Postures.Charge;
            if (CircleRemaining > 0d || !IsFreeToMove || AITarget == null || AITarget.CurrentHP <= 0 || ConditionRules.GetForcedBehaviorName(Combatant).Length > 0)
            {
                return;
            }

            CircleRemaining = ShortestCircleSeconds + RandomHelper.NextDouble();
            if (Stand.WantsToFlank(AITarget))
            {
                CircleRemaining = FlankSeconds;
            }

            Weapon ApproachWeapon = Encounter.GetAIApproachWeapon(Combatant);
            float Distance = GetStrikingDistance(ApproachWeapon);
            if (!IsMeleeWeapon(ApproachWeapon))
            {
                Distance = Math.Max(Distance, ActionArc.GetDistance(Combatant, AITarget));
            }

            Distance += AddedMeters * PracticeMath.UnitsPerMeter;
            WalkTo(Stand.GetPlace(AITarget, Distance, CircleSide * MathHelper.ToRadians(CircleDegrees)));
        }

        private static bool IsMeleeWeapon(Weapon AttackWeapon)
        {
            return AttackWeapon != null && AttackWeapon.WeaponType != Weapon.WeaponTypes.Range;
        }

        // How close it comes to strike. One without a weapon comes as close as with its fists, for what is its own to reach its foe.
        private float GetStrikingDistance(Weapon AttackWeapon)
        {
            float NearestDistance = ActionCombat.GetBodyDistance(Combatant, AITarget) * BodyRoomShare;
            if (!IsMeleeWeapon(AttackWeapon))
            {
                return Math.Max(NearestDistance, OverworldEncounter.GetReachUnits(Combatant, AITarget, UnarmedReachFeet) * ReachShare);
            }

            return Math.Max(NearestDistance, OverworldEncounter.GetMeleeReachUnits(Combatant, AITarget, AttackWeapon) * ReachShare);
        }

        private static double GetAnnounceSeconds(Weapon AttackWeapon)
        {
            if (AttackWeapon.HandType == Weapon.HandTypes.TwoHands || AttackWeapon.GetTechnique().Chain.IsHeavy)
            {
                return HeavyAnnounceSeconds;
            }

            return AnnounceSeconds;
        }

        private void WalkTo(Vector3 Place)
        {
            if (WalkPlace != null && Encounter.IsMoving(Combatant) && Vector3.Distance(Place, WalkPlace.GetPointFor(Combatant)) <= SamePlaceMeters * PracticeMath.UnitsPerMeter)
            {
                return;
            }

            WalkPlace = new FramedPoint(CombatFrame.FrameOf(Combatant), Place);
            Fighter.MoveOn();
            Encounter.WalkInAction(Combatant, Place);
            bool GoesAfterFoe = Combatant.Combat.Tactics.Posture == CombatTactics.Postures.Free || Combatant.Combat.Tactics.Posture == CombatTactics.Postures.Charge;
            if (GoesAfterFoe && AITarget != null && !Encounter.IsMoving(Combatant) && !ApproachAI.IsAt(Combatant, Place) && !IsBeside(AITarget))
            {
                // No way leads there, as to a place in the rock around a room: it goes up to its foe, until it finds a better one on the way.
                Encounter.WalkInAction(Combatant, FightStand.FreePoint(Combatant, AITarget, OverworldEncounter.GetAdjacentDistanceUnits(Combatant, AITarget)));
            }
        }

        private bool IsBeside(PlayerCharacter Foe)
        {
            return ActionArc.GetDistance(Combatant, Foe) <= OverworldEncounter.GetReachUnits(Combatant, Foe, UnarmedReachFeet);
        }
    }
}
