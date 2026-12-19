using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Opening or closing the built door leaf the activation context targets.
    /// </summary>
    public class BuiltDoorEffect : LifeFurnitureEffect
    {
        public const string BuiltDoorEffectName = "Built Door";

        private bool _Opens;

        public BuiltDoorEffect()
            : base(BuiltDoorEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Opens);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            BuiltDoorEffect LoadedEffect = new BuiltDoorEffect();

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

            FurnitureItem TargetLeaf = Params.ActivationContext.TargetObject.Furniture;

            return TargetLeaf.Kind == BoxKind.DoorLeaf && TargetLeaf.DoorSwing < 0f && TargetLeaf.Open != _Opens;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            ActivateAutomatedAction();
        }

        // The game's built door order walks to the handle and swings the leaf.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            BuiltDoor.Queue(ActivationContext.User, ActivationContext.TargetObject.Chunk, ActivationContext.TargetObject.Furniture);
        }

        #region Properties

        [Category("Built Door")]
        [Description("True to open a closed door leaf, false to close an open one.")]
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
