using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Sleeping in the bed the activation context targets.
    /// </summary>
    public class SleepInBedEffect : LifeFurnitureEffect
    {
        public const string SleepInBedEffectName = "Sleep In Bed";

        private const string SleepGoalName = "Sleep";

        private bool _UntilHealed;

        public SleepInBedEffect()
            : base(SleepInBedEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_UntilHealed);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            SleepInBedEffect LoadedEffect = new SleepInBedEffect();

            LoadedEffect._UntilHealed = BR.ReadBoolean();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return IsTargetingFurniture() && FurnitureUse.IsBed(Params.ActivationContext.TargetObject.Furniture);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            GiveFurnitureUseOrder(ActionToExecute, SleepGoalName);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetBed = ActivationContext.TargetObject;
            CatalogItem BedCatalogItem = BuildCatalog.Find(TargetBed.Tag);
            int BedComfort = 0;

            // A bed without a catalog entry gives no comfort.
            if (BedCatalogItem != null)
            {
                BedComfort = BedCatalogItem.Comfort;
            }

            SleepInBedAction SleepStep = new SleepInBedAction(ActivationContext.User, BedComfort, _UntilHealed);

            SleepStep.AtFurniture(TargetBed, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(SleepStep);
        }

        #region Properties

        [Category("Sleep")]
        [Description("True to keep sleeping until every wound has healed, false to wake once rested.")]
        [DefaultValue(false)]
        public bool UntilHealed
        {
            get
            {
                return _UntilHealed;
            }
            set
            {
                _UntilHealed = value;
            }
        }

        #endregion
    }
}
