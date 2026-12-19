using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Ordering an ale from the innkeeper or at the tavern counter the activation context targets.
    /// </summary>
    public class OrderAleEffect : LifeFurnitureEffect
    {
        public const string OrderAleEffectName = "Order Ale";

        private const string OrderAleGoalName = "Order ale";

        public OrderAleEffect()
            : base(OrderAleEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new OrderAleEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return !Params.ActivationContext.User.Inventory.IsCarrying(OrderAleAction.Ale) && GetTargetedCounter() != null;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter Customer = ActivationContext.User;
            AIObjective CurrentObjective = Customer.Orders.TopObjective();
            if (CurrentObjective != null && CurrentObjective.GoalName == OrderAleGoalName)
            {
                return;
            }

            if (!Customer.Inventory.CanAddItem(OrderAleAction.NewAle()))
            {
                Customer.Logs.AddLog("Could not order ale: your inventory is full.");
                return;
            }

            List<AutomatedAction> ListStep = new List<AutomatedAction>();

            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            if (ListStep.Count == 0)
            {
                return;
            }

            Customer.Orders.GiveOrder(OrderAleGoalName, StanceSequence.Splice(Customer.Movement.CurrentPose, ListStep));
        }

        // The tavern's order plan walks to the counter and waits for the innkeeper to serve.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            List<AutomatedAction> ListOrderStep = TavernLife.BuildAleOrder(ActivationContext.User, GetTargetedCounter());

            if (ListOrderStep != null)
            {
                ActivationContext.ListPlannedStep.AddRange(ListOrderStep);
            }
        }

        // The counter of the targeted innkeeper on shift, or the targeted counter when an innkeeper serves it.
        private FurnitureItem GetTargetedCounter()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            if (ActivationContext.Target != null)
            {
                return TavernLife.CounterForInnkeeper(ActivationContext.Target);
            }

            if (!IsTargetingFurniture())
            {
                return null;
            }

            FurnitureItem TargetCounter = ActivationContext.TargetObject.Furniture;
            if (TavernLife.ServesDrinks(TargetCounter.Interaction) && TavernLife.InnkeeperAt(TargetCounter) != null)
            {
                return TargetCounter;
            }

            return null;
        }
    }
}
