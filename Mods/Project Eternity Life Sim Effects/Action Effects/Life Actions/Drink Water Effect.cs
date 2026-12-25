using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Drinking from a healing fountain of a dungeon floor built in the world. It heals the whole group.
    /// </summary>
    public class DrinkWaterEffect : DungeonFurnitureEffect
    {
        public const string DrinkWaterEffectName = "Drink Water";

        public DrinkWaterEffect()
            : base(DrinkWaterEffectName, DungeonFountain.ArrayFurnitureName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new DrinkWaterEffect();
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            // Nobody has the time to drink in a fight.
            EffectActivationContext ActivationContext = Params.ActivationContext;
            return base.CanActivate(ActionToExecute) && !ActivationContext.User.Combat.IsInCombat
                && WorldStream.DungeonPlaces.GetGroupOf(ActivationContext.User).Place.HasWater(ActivationContext.TargetObject.Furniture);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetFountain = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new DrinkWaterStep(ActivationContext.User, TargetFountain.Chunk, TargetFountain.Furniture));
        }
    }
}
