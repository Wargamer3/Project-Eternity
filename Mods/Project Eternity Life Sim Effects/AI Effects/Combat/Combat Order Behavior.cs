using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Carries out the one-time order of the owner before anything else: strides to the ordered place, or uses the ordered capability on its target.
    /// Like any plan, it is drawn again from the state of the fight at each decision. The capability is used once its preview expects an outcome on the target;
    /// otherwise the owner walks toward the target, a Stride at a time, and gives the order up once it stands against it.
    /// A capability whose effects have no preview is used at once. The order ends when the plan that carries it out starts.
    /// </summary>
    public sealed class CombatOrderBehavior : CombatTurnBehavior
    {
        public CombatOrderBehavior()
            : base("Combat Order", 1000)
        {
        }

        public override AIBehavior Copy()
        {
            CombatOrderBehavior Clone = new CombatOrderBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter() || !Params.Owner.Combat.Tactics.HasOrder())
            {
                return ListSteps;
            }

            CombatOrder Order = Params.Owner.Combat.Tactics.GetOrder();
            if (Order.Kind == CombatOrder.Kinds.MoveTo)
            {
                PlanAIMove(Order, ListSteps);
            }
            else
            {
                PlanAICapability(Order, ListSteps);
            }

            return ListSteps;
        }

        private void PlanAIMove(CombatOrder Order, List<AutomatedAction> ListSteps)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            Vector3 Destination = Order.GetDestination(Owner.SharedMapContex.CurrentMapInfo);
            if (Vector3.Distance(Owner.Position, Destination) <= 2f * NavMeshLimits.AgentRadius)
            {
                ListSteps.Add(new CombatOrderDoneStep(Owner));
                return;
            }

            if (Encounter.CanUseStride(Owner))
            {
                ListSteps.Add(new CombatStrideStep(Owner, Encounter, Destination));
            }
        }

        private void PlanAICapability(CombatOrder Order, List<AutomatedAction> ListSteps)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (Order.Target.CurrentHP <= 0 || !Encounter.Fight.Bodies.Contains(Order.Target))
            {
                ListSteps.Add(new CombatOrderDoneStep(Owner));
                return;
            }

            Order.Capability.Init(Params);
            bool IsFullyPreviewed;
            AIActionPreview CapabilityPreview = GetAIPreview(Order.Capability, Order.Target, out IsFullyPreviewed);
            if (!IsFullyPreviewed || HasPreviewedOutcome(CapabilityPreview))
            {
                if (Encounter.CanAct(Owner) && Owner.Combat.ActionsLeft >= Owner.Combat.GetDiscountedActionCost(Order.Capability))
                {
                    ListSteps.Add(new CombatOrderDoneStep(Owner));
                    ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, Order.Capability, Order.Target, null));
                }

                return;
            }

            Vector3 Contact = FightStand.FreePoint(Owner, Order.Target, OverworldEncounter.GetAdjacentDistanceUnits(Owner, Order.Target));
            if (Order.Target == Owner || Vector3.Distance(Owner.Position, Contact) <= 2f * NavMeshLimits.AgentRadius)
            {
                ListSteps.Add(new CombatOrderDoneStep(Owner));
            }
            else if (Encounter.CanUseStride(Owner))
            {
                ListSteps.Add(new CombatStrideStep(Owner, Encounter, Contact));
            }
        }

        private static bool HasPreviewedOutcome(AIActionPreview CapabilityPreview)
        {
            return CapabilityPreview.ExpectedDamage > 0 || CapabilityPreview.ExpectedHealing > 0 || CapabilityPreview.ExpectedAddedStrikeDamage > 0
                || CapabilityPreview.ExpectedHostileTargetCount > 0
                || CapabilityPreview.ExpectedStrikeCount > 0 || CapabilityPreview.ExpectedThrownWeapon != null;
        }
    }
}
