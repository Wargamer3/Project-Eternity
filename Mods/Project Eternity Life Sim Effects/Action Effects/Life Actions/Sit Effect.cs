using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Sitting on the seat the activation context targets.
    /// </summary>
    public class SitEffect : LifeFurnitureEffect
    {
        public const string SitEffectName = "Sit";

        public SitEffect()
            : base(SitEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new SitEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return IsTargetingFurniture() && FurnitureUse.IsSeat(Params.ActivationContext.TargetObject.Furniture);
        }

        // The player's order goes through the game's seat plan, which picks a free place on the seat and walks to it.
        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            SitInteraction.QueueSit(ActivationContext.User, ActivationContext.TargetObject.Furniture, ActivationContext.TargetObject.Chunk);
        }

        // Sits at the place of the seat the use position gives.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            SitAction SitStep = new SitAction(ActivationContext.User);

            SitStep.AtFurniture(ActivationContext.TargetObject, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(SitStep);
        }
    }
}
