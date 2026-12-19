using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Drinking the carried ale on the seat the activation context targets.
    /// </summary>
    public class DrinkAleEffect : LifeFurnitureEffect
    {
        public const string DrinkAleEffectName = "Drink Ale";

        public DrinkAleEffect()
            : base(DrinkAleEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new DrinkAleEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            return IsTargetingFurniture() && FurnitureUse.IsSeat(ActivationContext.TargetObject.Furniture) && ActivationContext.User.Inventory.IsCarrying(OrderAleAction.Ale);
        }

        // The player's order goes through the game's seat plan when the drinker is not seated there yet.
        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            DrinkAleAction.QueueDrink(ActivationContext.User, ActivationContext.TargetObject.Furniture, ActivationContext.TargetObject.Chunk);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            ActivationContext.ListPlannedStep.Add(new DrinkAleAction(ActivationContext.User));
        }
    }
}
