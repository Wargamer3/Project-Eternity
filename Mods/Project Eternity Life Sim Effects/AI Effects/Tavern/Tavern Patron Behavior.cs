using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a resident patron does at the tavern it drinks at.
    /// </summary>
    public abstract class TavernPatronBehavior : FurnitureNeedBehavior
    {
        private const string TavernGoalName = "Tavern";
        // Above the needs: a patron at its tavern drinks first.
        protected const int PatronWeight = 100;
        protected const double WaitSeconds = 1d;

        protected TavernPatronBehavior(string BehaviorName)
            : base(TavernGoalName, BehaviorName)
        {
        }

        // The building of the tavern the owner drinks at. Null when the owner is no patron or the tavern is not loaded around it.
        protected Structure GetPatronTavernBuilding()
        {
            PlayerCharacter Patron = Params.Owner;
            BuildingZone Tavern = TavernLife.GetPatronTavern(Patron);
            if (Tavern == null || Tavern.Structure == null || !Tavern.Structure.PiecesLoaded || Patron.SharedMapContex.CurrentMapInfo == null)
            {
                return null;
            }

            return Tavern.Structure;
        }

        // The closed door the owner has to open to get in. Null when nothing keeps it out: a seated patron is already in.
        protected FurnitureItem GetClosedEntranceDoor()
        {
            PlayerCharacter Patron = Params.Owner;
            if (Patron.Movement.Seating.Active)
            {
                return null;
            }

            BuildingZone Tavern = TavernLife.GetPatronTavern(Patron);
            foreach (FurnitureItem EntranceDoor in Tavern.Structure.Furniture)
            {
                if (EntranceDoor.Kind == BoxKind.DoorLeaf && !EntranceDoor.Open && TavernLife.OutsideEntrance(Patron, Tavern, EntranceDoor))
                {
                    return EntranceDoor;
                }
            }

            return null;
        }

        // Adds to the plan what the life capability does at a piece of the tavern's furniture.
        protected void ActivateLifeCapabilityOnTavernFurniture(string CapabilityFileName, FurnitureItem TavernFurniture, List<AutomatedAction> ListStep)
        {
            PlayerCharacter Patron = Params.Owner;
            InteractTarget FurnitureTarget = new InteractTarget();

            FurnitureTarget.InteractingCharacter = Patron;
            FurnitureTarget.SetFurnitureTarget(Patron.SharedMapContex.CurrentMapInfo, TavernFurniture);
            ActivateLifeCapability(CapabilityFileName, FurnitureTarget.TargetObject, FurnitureTarget.TargetUsePosition, ListStep);
        }
    }
}
