using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Opening a chest of a dungeon floor built in the world. Its gold and goods go to the household.
    /// </summary>
    public class OpenChestEffect : DungeonFurnitureEffect
    {
        public const string OpenChestEffectName = "Open Chest";

        public OpenChestEffect()
            : base(OpenChestEffectName, DungeonKit.ChestName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new OpenChestEffect();
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            return base.CanActivate(ActionToExecute) && WorldStream.DungeonPlaces.GetGroupOf(ActivationContext.User).Place.IsChestClosed(ActivationContext.TargetObject.Furniture);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetChest = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new OpenChestStep(ActivationContext.User, TargetChest.Chunk, TargetChest.Furniture));
        }
    }
}
