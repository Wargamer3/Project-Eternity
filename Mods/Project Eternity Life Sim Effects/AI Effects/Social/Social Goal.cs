using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class TalkBehavior : LifeSimBehavior
    {
        public TalkBehavior()
            : base("Social", "Talk")
        {
        }

        public override AIBehavior Copy()
        {
            TalkBehavior Clone = new TalkBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null)
            {
                return new List<AutomatedAction>();
            }
            else
            {
                return GetTalkPlan();
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Social < Params.Owner.AI.SocialBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Social, Params.Owner.AI.SocialBehaviorThreshold);
            AnswersCriticalNeed = true;
            if (GetTalkPlan().Exists(ActiveAction => ActiveAction is SocialStep))
            {
                EligibilityWeight = 40;
            }
        }

        /// <summary>
        /// Talks to the nearest visible character the owner can reach.
        /// </summary>
        private List<AutomatedAction> GetTalkPlan()
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null)
            {
                return ListSteps;
            }

            PlayerCharacter NearestCharacter = null;
            float NearestDistanceSquared = float.MaxValue;
            foreach (PlayerCharacter VisibleCharacter in Owner.AI.Belief.ListVisibleCharacter)
            {
                if (!SocialStep.CanMeet(Owner, VisibleCharacter))
                {
                    continue;
                }

                float DistanceSquared = Vector3.DistanceSquared(Owner.Position, VisibleCharacter.Position);
                if (DistanceSquared >= NearestDistanceSquared)
                {
                    continue;
                }

                List<AutomatedAction> ListMeetingStep = new List<AutomatedAction>();
                if (!LifePlan.AppendMeetingTravel(Owner, VisibleCharacter, ListMeetingStep))
                {
                    continue;
                }

                ListSteps = ListMeetingStep;
                NearestCharacter = VisibleCharacter;
                NearestDistanceSquared = DistanceSquared;
            }

            if (NearestCharacter == null)
            {
                return ListSteps;
            }

            CharacterCapability TalkCapability = LifeSimCharacterParams.GetLifeCapability("Talk");

            Params.ActivationContext.ActivatedAction = TalkCapability;
            Params.ActivationContext.User = Owner;
            Params.ActivationContext.Target = NearestCharacter;
            Params.ActivationContext.Session = null;
            Params.ActivationContext.TargetObject = null;
            Params.ActivationContext.ListPlannedStep = ListSteps;
            TalkCapability.Init(Params);
            foreach (ActionEffect ActiveEffect in TalkCapability.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }
    }
}
