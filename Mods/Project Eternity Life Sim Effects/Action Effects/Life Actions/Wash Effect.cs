using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Washing at the fixture the activation context targets. The player's menu and the AI behavior both activate it.
    /// </summary>
    public class WashEffect : LifeFurnitureEffect
    {
        public const string WashEffectName = "Wash";

        private const string HygieneGoalName = "Hygiene";
        private const int HygieneReliefPerCatalogPoint = 5;

        public WashEffect()
            : base(WashEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new WashEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return IsTargetingFurniture() && FurniturePrivacy.IsWashFixture(Params.ActivationContext.TargetObject.Tag);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            GiveFurnitureUseOrder(ActionToExecute, HygieneGoalName);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetFixture = ActivationContext.TargetObject;
            CatalogItem FixtureCatalogItem = BuildCatalog.Find(TargetFixture.Tag);
            int HygieneRelief = 0;

            // A plain "Sink" is a wash fixture without a catalog entry: washing there cleans nothing.
            if (FixtureCatalogItem != null)
            {
                HygieneRelief = FixtureCatalogItem.Hygiene * HygieneReliefPerCatalogPoint;
            }

            WashAction WashStep = new WashAction(ActivationContext.User, HygieneRelief);

            WashStep.AtFurniture(TargetFixture, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(WashStep);
        }
    }

    public class WashAction : LifeSimStep
    {
        private const string StepName = "Wash";
        private const double WashSeconds = 4;

        private readonly int HygieneRelief;

        public WashAction(PlayerCharacter Owner, int HygieneRelief)
            : base(StepName, Owner, WashSeconds)
        {
            this.HygieneRelief = HygieneRelief;
        }

        protected override AutomatedAction Copy()
        {
            return new WashAction(Owner, HygieneRelief);
        }

        protected override void OnFinished()
        {
            Owner.Hygiene = System.Math.Max(0, Owner.Hygiene - HygieneRelief);
        }
    }
}
