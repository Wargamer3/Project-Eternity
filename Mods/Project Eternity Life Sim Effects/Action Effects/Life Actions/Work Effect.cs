using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Working for the household at the work furniture the activation context targets.
    /// </summary>
    public class WorkEffect : LifeFurnitureEffect
    {
        public const string WorkEffectName = "Work";

        public WorkEffect()
            : base(WorkEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new WorkEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            if (!IsTargetingFurniture() || Params.ActivationContext.Session == null)
            {
                return false;
            }

            string FurnitureName = Params.ActivationContext.TargetObject.Tag;

            return FurnitureName == "Garden Plot" || FurnitureName == "Fishing Spot" || FurnitureName == "Forge" || FurnitureName == "Alchemy Bench";
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            ActivateAutomatedAction();
        }

        // The household's work order plans the walk and the work itself.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            DungeonOrders.WorkHere(ActivationContext.User, ActivationContext.TargetObject.Furniture, ActivationContext.Session.Home);
        }
    }
}
