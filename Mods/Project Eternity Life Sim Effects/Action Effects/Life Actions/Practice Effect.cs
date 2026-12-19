using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Starting a practice fight against the combat dummy the activation context targets.
    /// </summary>
    public class PracticeEffect : LifeFurnitureEffect
    {
        public const string PracticeEffectName = "Practice";

        private const string PracticeGoalName = "Practice";

        public PracticeEffect()
            : base(PracticeEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new PracticeEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return IsTargetingFurniture() && Params.ActivationContext.TargetObject.Tag == PracticeEncounter.Interaction;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlaySession Session = Params.ActivationContext.Session;
            if (Session == null || Session.Practice != null)
            {
                return;
            }

            GiveFurnitureUseOrder(ActionToExecute, PracticeGoalName);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BeginPracticeStep PracticeStep = new BeginPracticeStep(ActivationContext.User, ActivationContext.Session, ActivationContext.TargetObject.Furniture);

            PracticeStep.AtFurniture(ActivationContext.TargetObject, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(PracticeStep);
        }
    }
}
