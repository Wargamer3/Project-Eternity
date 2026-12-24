using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Freeing the captive of a dungeon floor the activation context targets. It follows the group from then on.
    /// </summary>
    public class FreeCaptiveEffect : ActionEffect
    {
        public const string FreeCaptiveEffectName = "Free Captive";

        // How far from the captive its savior stops.
        private const float MeetingDistance = 20f;

        public FreeCaptiveEffect()
            : base(FreeCaptiveEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new FreeCaptiveEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return Params.ActivationContext.Target != null && FreeCaptiveStep.CanFree(Params.ActivationContext.User, Params.ActivationContext.Target);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter User = ActivationContext.User;
            PlayerCharacter Captive = ActivationContext.Target;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();

            if (!FreeCaptiveStep.IsInReach(User, Captive))
            {
                Vector3 TowardUser = ArenaGround.GetWorldPosition(User) - ArenaGround.GetWorldPosition(Captive);
                TowardUser.Z = 0f;
                Vector3 MeetingPoint = Captive.Position + Vector3.Normalize(TowardUser) * MeetingDistance;
                if (!CharacterJourney.AppendTravelSteps(User, Captive.SharedMapContex.CurrentMapInfo, MeetingPoint, ListStep))
                {
                    User.Logs.AddLog("No way leads there.");
                    return;
                }
            }

            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            User.Orders.GiveOrder(ActionToExecute.Name, StanceSequence.Splice(User.Movement.CurrentPose, ListStep));
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            ActivationContext.ListPlannedStep.Add(new FreeCaptiveStep(ActivationContext.User, ActivationContext.Target));
        }
    }
}
