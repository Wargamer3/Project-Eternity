using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Turning on or off the screen the activation context targets.
    /// </summary>
    public class ScreenPowerEffect : LifeFurnitureEffect
    {
        public const string ScreenPowerEffectName = "Screen Power";

        private bool _Opens;

        public ScreenPowerEffect()
            : base(ScreenPowerEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Opens);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            ScreenPowerEffect LoadedEffect = new ScreenPowerEffect();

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

            FurnitureItem TargetScreen = Params.ActivationContext.TargetObject.Furniture;

            return FurnitureUse.IsScreen(TargetScreen) && TargetScreen.Open != _Opens;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            GiveFurnitureUseOrder(ActionToExecute, ActionToExecute.Name);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetScreen = ActivationContext.TargetObject;
            ScreenPowerAction PowerStep = new ScreenPowerAction(ActivationContext.User, TargetScreen.Furniture, _Opens, TargetScreen.Chunk);

            PowerStep.AtFurniture(TargetScreen, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(PowerStep);
        }

        #region Properties

        [Category("Screen")]
        [Description("True to turn on a screen that is off, false to turn off one that is on.")]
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
