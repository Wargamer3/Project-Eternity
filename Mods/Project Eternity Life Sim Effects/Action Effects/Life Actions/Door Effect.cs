using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Opening, locking, unlocking or breaking the passage door the activation context targets.
    /// </summary>
    public class DoorEffect : ActionEffect
    {
        public enum DoorInteractions { Open, Lock, Unlock, Break }

        public const string DoorEffectName = "Door";

        private const string DoorGoalName = "Door";

        private DoorInteractions _DoorInteraction;

        public DoorEffect()
            : base(DoorEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_DoorInteraction));
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            DoorEffect LoadedEffect = new DoorEffect();

            LoadedEffect._DoorInteraction = (DoorInteractions)BR.ReadByte();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetDoor = ActivationContext.TargetObject;
            if (TargetDoor == null || TargetDoor.Kind != WorldMarkerKind.Door)
            {
                return false;
            }

            switch (_DoorInteraction)
            {
                case DoorInteractions.Open:
                    return LifePlan.CanOpen(ActivationContext.User, TargetDoor.Name);

                case DoorInteractions.Lock:
                    return LifePlan.CanLock(ActivationContext.User, TargetDoor.Name);

                case DoorInteractions.Unlock:
                    return LifePlan.CanUnlock(ActivationContext.User, TargetDoor.Name);

                case DoorInteractions.Break:
                    return LifePlan.CanBreak(ActivationContext.User, TargetDoor.Name);
            }

            return false;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();

            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            if (ListStep.Count == 0)
            {
                return;
            }

            ActivationContext.User.Orders.GiveOrder(DoorGoalName, ListStep);
        }

        // The game's door plan walks to the door before using it.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            ActivationContext.ListPlannedStep.AddRange(LifePlan.UseDoor(ActivationContext.User, ActivationContext.TargetObject.Name, GetDoorPlanInteractionName()));
        }

        private string GetDoorPlanInteractionName()
        {
            switch (_DoorInteraction)
            {
                case DoorInteractions.Lock:
                    return "Lock Door";

                case DoorInteractions.Unlock:
                    return "Unlock Door";

                case DoorInteractions.Break:
                    return "Break Door";
            }

            return "Open Door";
        }

        #region Properties

        [Category("Door")]
        [Description("What the character does to the targeted door.")]
        [DefaultValue(DoorInteractions.Open)]
        public DoorInteractions DoorInteraction
        {
            get
            {
                return _DoorInteraction;
            }
            set
            {
                _DoorInteraction = value;
            }
        }

        #endregion
    }
}
