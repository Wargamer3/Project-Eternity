using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Opening or closing the cabinet of the secretary desk the activation context targets.
    /// </summary>
    public class SecretaryDeskEffect : LifeFurnitureEffect
    {
        public const string SecretaryDeskEffectName = "Secretary Desk";

        private bool _Opens;

        public SecretaryDeskEffect()
            : base(SecretaryDeskEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Opens);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            SecretaryDeskEffect LoadedEffect = new SecretaryDeskEffect();

            LoadedEffect._Opens = BR.ReadBoolean();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            if (!IsTargetingFurniture())
            {
                return false;
            }

            FurnitureItem TargetDesk = Params.ActivationContext.TargetObject.Furniture;

            return TargetDesk.Interaction == SecretaryDeskInteraction.DeskName && TargetDesk.DeskOpening < 0f && TargetDesk.Open != _Opens;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            GiveFurnitureUseOrder(ActionToExecute, ActionToExecute.Name);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetDesk = ActivationContext.TargetObject;
            SecretaryDeskMotion DeskStep = new SecretaryDeskMotion(ActivationContext.User, TargetDesk.Furniture, TargetDesk.Chunk, ActivationContext.ActivatedAction.Name, _Opens);

            DeskStep.AtFurniture(TargetDesk, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(DeskStep);
        }

        #region Properties

        [Category("Secretary Desk")]
        [Description("True to open a closed cabinet, false to close an open one.")]
        [DefaultValue(false)]
        public bool Opens
        {
            get
            {
                return _Opens;
            }
            set
            {
                _Opens = value;
            }
        }

        #endregion
    }
}
