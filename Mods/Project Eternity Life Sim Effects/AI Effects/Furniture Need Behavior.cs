using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A need the character satisfies at a piece of furniture it knows about.
    /// </summary>
    public abstract class FurnitureNeedBehavior : LifeSimBehavior
    {
        protected FurnitureNeedBehavior(string GoalName, string BehaviorName)
            : base(GoalName, BehaviorName)
        {
        }

        protected bool IsFurnitureFree(BelievedObject KnownFurniture, Vector3 UsePosition)
        {
            PlayerCharacter Owner = Params.Owner;

            if (FurniturePrivacy.BlockingUse(Owner, KnownFurniture.Chunk, UsePosition) != null)
            {
                return false;
            }

            if (KnownFurniture.Furniture == null)
            {
                return true;
            }

            return FurnitureUse.Available(KnownFurniture.Furniture, Owner, UsePosition - KnownFurniture.LocalPosition + KnownFurniture.Furniture.Position);
        }

        // Adds to the plan what the life capability does at the known furniture, used from the given position.
        protected void ActivateLifeCapability(string CapabilityFileName, BelievedObject KnownFurniture, Vector3 UsePosition, List<AutomatedAction> ListStep)
        {
            CharacterCapability LifeCapability = LifeSimCharacterParams.GetLifeCapability(CapabilityFileName);

            Params.ActivationContext.ActivatedAction = LifeCapability;
            Params.ActivationContext.User = Params.Owner;
            Params.ActivationContext.Target = null;
            Params.ActivationContext.Session = null;
            Params.ActivationContext.TargetObject = KnownFurniture;
            Params.ActivationContext.TargetUsePosition = UsePosition;
            Params.ActivationContext.ListPlannedStep = ListStep;
            LifeCapability.Init(Params);
            foreach (ActionEffect ActiveEffect in LifeCapability.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }
        }

        protected bool IsKnownSeat(BelievedObject KnownObject)
        {
            if (KnownObject == null || KnownObject.Kind != WorldMarkerKind.Object)
            {
                return false;
            }

            CatalogItem SeatCatalogItem = BuildCatalog.Find(KnownObject.Tag);

            return SeatCatalogItem != null && SeatCatalogItem.Seat;
        }
    }
}
