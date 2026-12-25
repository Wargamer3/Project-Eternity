using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The use of a piece of furniture of a dungeon floor built in the world, the one the activation context targets.
    /// </summary>
    public abstract class DungeonFurnitureEffect : LifeFurnitureEffect
    {
        private readonly string[] ArrayFurnitureName;

        protected DungeonFurnitureEffect(string EffectTypeName, params string[] ArrayFurnitureName)
            : base(EffectTypeName)
        {
            this.ArrayFurnitureName = ArrayFurnitureName;
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return IsTargetingFurniture() && Array.IndexOf(ArrayFurnitureName, Params.ActivationContext.TargetObject.Tag) >= 0
                && WorldStream.DungeonPlaces.GetGroupOf(Params.ActivationContext.User) != null;
        }

        // A character already beside the furniture uses it without walking.
        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter User = ActivationContext.User;
            BelievedObject TargetFurniture = ActivationContext.TargetObject;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();

            if (!DungeonFurnitureStep.IsBeside(User, TargetFurniture.Chunk, TargetFurniture.Furniture)
                && !CharacterJourney.AppendTravelSteps(User, TargetFurniture.Chunk, ActivationContext.TargetUsePosition, ListStep))
            {
                User.Logs.AddLog("No way leads there.");
                return;
            }

            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            User.Orders.GiveOrder(ActionToExecute.Name, ListStep);
        }
    }
}
