using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Using the toilet the activation context targets.
    /// </summary>
    public class UseToiletEffect : LifeFurnitureEffect
    {
        public const string UseToiletEffectName = "Use Toilet";

        private const string BladderGoalName = "Bladder";

        public UseToiletEffect()
            : base(UseToiletEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new UseToiletEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return IsTargetingFurniture() && FurniturePrivacy.IsToilet(Params.ActivationContext.TargetObject.Tag);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            GiveFurnitureUseOrder(ActionToExecute, BladderGoalName);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            ToiletAction ToiletStep = new ToiletAction(ActivationContext.User);

            ToiletStep.AtFurniture(ActivationContext.TargetObject, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(ToiletStep);
        }
    }

    public class ToiletAction : LifeSimStep
    {
        private const string StepName = "Use Toilet";
        private const double ToiletSeconds = 4;
        private const int BladderRelief = 60;

        public ToiletAction(PlayerCharacter Owner)
            : base(StepName, Owner, ToiletSeconds)
        {
        }

        protected override void OnFinished()
        {
            Owner.Bladder = System.Math.Max(0, Owner.Bladder - BladderRelief);
        }

        protected override AutomatedAction Copy()
        {
            return new ToiletAction(Owner);
        }
    }
}
