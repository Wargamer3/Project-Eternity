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
        private enum BodyOrders { None, Strike, Approach, Walk, Guard }

        private const double ShortestPauseSeconds = 2d;
        private const double PauseSpanSeconds = 1.4d;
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
        // How close to its reach it comes.
        private const float ReachShare = .7f;
        // It is close enough within this many times that distance.
        private const float ReachedShare = 1.2f;
        private const float UnarmedReachFeet = 5f;
        private const float TurnRate = 6f;
        // A walk under way goes on while its foe stays this close to where it leads.
        private const float SamePlaceMeters = .5f;
        // A place this much farther from its foe than its attack reaches isn't one it goes to for its attack.
        private const float ApproachMeters = 1f;

        private readonly OverworldEncounter Encounter;
        private readonly ActionFighter Fighter;
        private readonly PlayerCharacter Combatant;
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
        // Where it was told to go, seen from its foe for an approach.
        private Vector3 OrderedPlace;
        // Where the walk under way leads.
        private Vector3 WalkPlace;
        // The order of its leader it last decided with. Null without one.
        private CombatOrder KnownOrder;
        private bool KeepsGuard;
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

            // They don't all strike at the same time.
            PauseRemaining = Rank % 4 * .35d;
        }

        public bool IsStrikingAt(PlayerCharacter Target)
        {
            return AITarget == Target && Fighter.IsAttacking();
        }

        // A player takes the body, or leaves it: nothing the brain had in mind stays.
        public void Forget()
        {
            BodyOrder = BodyOrders.None;
            KeepsGuard = false;
            IsPlaying = false;
            WaitsForDecision = false;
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
            OrderedPlace = Destination;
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

            OrderedPlace = FromFoe;
            GiveOrder(BodyOrders.Approach);
        }

        // A behavior keeps its guard up, facing the closest foe.
        public void OrderGuard()
        {
            AITarget = Encounter.Fight.NearestHostile(Combatant);
            GiveOrder(BodyOrders.Guard);
            OrderRemaining = ShortestGuardSeconds + RandomHelper.NextDouble() * GuardSpanSeconds;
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

            WaitsForDecision = IsDecisionDue();
            if (!WaitsForDecision)
            {
                CarryOut();
            }
            else if (Encounter.Action.TakeDecisionTurn())
            {
                WaitsForDecision = false;
                Decide(gameTime);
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

            return OrderRemaining <= 0d || AITarget == null || AITarget.CurrentHP <= 0;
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

        private void Decide(GameTime gameTime)
        {
            BodyOrder = BodyOrders.None;
            KnownOrder = Combatant.Combat.Tactics.GetOrder();
            if (Encounter.Action.IsOnPlayersSide(Combatant))
            {
                Combatant.AI.JoinPartyFight();
            }

            bool HasPlan = Encounter.DecideInAction(Combatant, gameTime);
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
            }
        }

        private void RestAfterPlan()
        {
            IsPlaying = false;
            int SpentActions = Math.Max(0, Encounter.GetActionsPerDecision(Combatant) - Combatant.Combat.ActionsLeft);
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

                case BodyOrders.None:
                    MoveAround();
                    break;
            }
        }

        private void CarryOutStrike()
        {
            float StrikingDistance = GetStrikingDistance(StrikeWeapon);
            if (!ActionArc.IsWithinReach(Combatant, AITarget, StrikeWeapon) || ActionArc.GetDistance(Combatant, AITarget) > StrikingDistance * ReachedShare)
            {
                WalkAround(StrikingDistance, 0f);
                return;
            }

            if (Encounter.Action.IsCrowded(AITarget))
            {
                MoveAround();
                return;
            }

            // It turns to its foe on its feet.
            Encounter.StopWalk(Combatant);
            if (Encounter.IsMoving(Combatant) || !ActionArc.IsInFront(Combatant, AITarget, 90f))
            {
                return;
            }

            BodyOrder = BodyOrders.None;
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
                WalkAround(StrikingDistance, 0f);
            }
            else
            {
                WalkTo(CombatFrame.PositionSeenBy(Combatant, AITarget) + OrderedPlace);
            }
        }

        private void CarryOutWalk()
        {
            if (ApproachAI.IsAt(Combatant, OrderedPlace))
            {
                FinishOrder();
            }
            else
            {
                WalkTo(OrderedPlace);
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

        // It waits for its next decision on its feet, unless its posture keeps it somewhere.
        private void MoveAround()
        {
            CombatTactics.Postures Posture = Combatant.Combat.Tactics.Posture;
            bool IsFreeToMove = Posture == CombatTactics.Postures.Free || Posture == CombatTactics.Postures.Charge;
            if (CircleRemaining > 0d || !IsFreeToMove || AITarget == null || AITarget.CurrentHP <= 0 || ConditionRules.GetForcedBehaviorName(Combatant).Length > 0)
            {
                return;
            }

            CircleRemaining = ShortestCircleSeconds + RandomHelper.NextDouble();
            Weapon ApproachWeapon = Encounter.GetAIApproachWeapon(Combatant);
            float Distance = GetStrikingDistance(ApproachWeapon);
            if (!IsMeleeWeapon(ApproachWeapon))
            {
                Distance = Math.Max(Distance, ActionArc.GetDistance(Combatant, AITarget));
            }

            WalkAround(Distance, CircleSide * MathHelper.ToRadians(CircleDegrees));
        }

        private static bool IsMeleeWeapon(Weapon AttackWeapon)
        {
            return AttackWeapon != null && AttackWeapon.WeaponType != Weapon.WeaponTypes.Range;
        }

        // How close it comes to strike. One without a weapon comes as close as with its fists, for what is its own to reach its foe.
        private float GetStrikingDistance(Weapon AttackWeapon)
        {
            if (!IsMeleeWeapon(AttackWeapon))
            {
                return OverworldEncounter.GetReachUnits(Combatant, AITarget, UnarmedReachFeet) * ReachShare;
            }

            return OverworldEncounter.GetMeleeReachUnits(Combatant, AITarget, AttackWeapon) * ReachShare;
        }

        private static double GetAnnounceSeconds(Weapon AttackWeapon)
        {
            if (AttackWeapon.HandType == Weapon.HandTypes.TwoHands || MeleeStrikeMotion.GetMotion(AttackWeapon).ClipName == "Heavy Slam")
            {
                return HeavyAnnounceSeconds;
            }

            return AnnounceSeconds;
        }

        // Walks to a place at the distance from its foe, on the side the creature stands, turned around it by the angle.
        private void WalkAround(float Distance, float Angle)
        {
            WalkTo(GetFreePlace(Distance, ActionArc.GetYawTo(Combatant, AITarget) + MathHelper.Pi + Angle));
        }

        private void WalkTo(Vector3 Place)
        {
            if (Encounter.IsMoving(Combatant) && Vector3.Distance(Place, WalkPlace) <= SamePlaceMeters * PracticeMath.UnitsPerMeter)
            {
                return;
            }

            WalkPlace = Place;
            Fighter.MoveOn();
            Encounter.WalkInAction(Combatant, Place);
        }

        // The place around the target closest to that side where nobody else stands, so that foes surround it instead of crowding on one side.
        private Vector3 GetFreePlace(float Distance, float Yaw)
        {
            Vector3 TargetPosition = CombatFrame.PositionSeenBy(Combatant, AITarget);
            Vector3 WantedPlace = GetPlace(TargetPosition, Distance, Yaw);
            for (float Turn = 0f; Turn <= MathHelper.Pi; Turn += MathHelper.ToRadians(CircleDegrees))
            {
                Vector3 Place = GetPlace(TargetPosition, Distance, Yaw + Turn * CircleSide);
                if (!Encounter.Action.IsTaken(Combatant, Place))
                {
                    return Place;
                }

                Place = GetPlace(TargetPosition, Distance, Yaw - Turn * CircleSide);
                if (!Encounter.Action.IsTaken(Combatant, Place))
                {
                    return Place;
                }
            }

            return WantedPlace;
        }

        private static Vector3 GetPlace(Vector3 TargetPosition, float Distance, float Yaw)
        {
            return TargetPosition + new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f) * Distance;
        }
    }
}
