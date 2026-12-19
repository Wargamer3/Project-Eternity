using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A life capability used at a piece of furniture.
    /// </summary>
    public abstract class LifeFurnitureEffect : ActionEffect
    {
        protected LifeFurnitureEffect(string EffectTypeName)
            : base(EffectTypeName)
        {
        }

        // True when the activation context targets a piece of furniture that is there.
        protected bool IsTargetingFurniture()
        {
            BelievedObject TargetFurniture = Params.ActivationContext.TargetObject;

            return TargetFurniture != null && TargetFurniture.Kind == WorldMarkerKind.Object && TargetFurniture.Furniture != null;
        }

        // The player's order: walks to where the targeted furniture is used, then does what the capability's effects add to the plan.
        protected void GiveFurnitureUseOrder(CharacterCapability ActionToExecute, string GoalName)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter User = ActivationContext.User;
            BelievedObject TargetFurniture = ActivationContext.TargetObject;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            List<NavCut> ListFurnitureCut = FurnitureUse.GetFurnitureNavigationCuts(TargetFurniture.Furniture, TargetFurniture.Chunk);

            if (!CharacterJourney.AppendTravelSteps(User, TargetFurniture.Chunk, ActivationContext.TargetUsePosition, ListStep, ListFurnitureCut))
            {
                return;
            }

            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            User.Orders.GiveOrder(GoalName, ListStep);
        }
    }
}
