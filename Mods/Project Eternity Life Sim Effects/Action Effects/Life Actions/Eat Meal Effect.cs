using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Eating a meal out of the fridge the activation context targets.
    /// </summary>
    public class EatMealEffect : LifeFurnitureEffect
    {
        public const string EatMealEffectName = "Eat Meal";

        private const string EatGoalName = "Eat";

        public EatMealEffect()
            : base(EatMealEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EatMealEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            if (!IsTargetingFurniture())
            {
                return false;
            }

            string FurnitureName = Params.ActivationContext.TargetObject.Tag;

            return FurnitureName == "Fridge" || FurnitureName == "Kitchen Fridge";
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            GiveFurnitureUseOrder(ActionToExecute, EatGoalName);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            EatMealAction MealStep = new EatMealAction(ActivationContext.User, null);

            MealStep.AtFurniture(ActivationContext.TargetObject, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(MealStep);
        }
    }
}
