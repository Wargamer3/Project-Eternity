using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class TalkBehavior : LifeSimBehavior
    {
        private const int MostPeopleConsidered = 3;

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

            PlayerCharacter MetCharacter = null;
            foreach (PlayerCharacter VisibleCharacter in GetPeopleByDistance(Owner))
            {
                if (LifePlan.AppendMeetingTravel(Owner, VisibleCharacter, ListSteps))
                {
                    MetCharacter = VisibleCharacter;
                    break;
                }
            }

            if (MetCharacter == null)
            {
                return ListSteps;
            }

            CharacterCapability TalkCapability = LifeSimCharacterParams.GetLifeCapability("Talk");

            Params.ActivationContext.ActivatedAction = TalkCapability;
            Params.ActivationContext.User = Owner;
            Params.ActivationContext.Target = MetCharacter;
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

        // The nearest visible people the owner could talk to.
        private static List<PlayerCharacter> GetPeopleByDistance(PlayerCharacter Owner)
        {
            List<PlayerCharacter> ListPerson = new List<PlayerCharacter>();
            List<float> ListDistance = new List<float>();
            foreach (PlayerCharacter VisibleCharacter in Owner.AI.Belief.ListVisibleCharacter)
            {
                if (!SocialStep.CanMeet(Owner, VisibleCharacter))
                {
                    continue;
                }

                Vector3 Place = ChunkOrigin.Rebase(VisibleCharacter.Position, VisibleCharacter.SharedMapContex.CurrentMapInfo, Owner.SharedMapContex.CurrentMapInfo);
                float Distance = Vector3.DistanceSquared(Owner.Position, Place);
                int Index = 0;
                while (Index < ListDistance.Count && ListDistance[Index] <= Distance)
                {
                    Index++;
                }

                ListPerson.Insert(Index, VisibleCharacter);
                ListDistance.Insert(Index, Distance);
            }

            if (ListPerson.Count > MostPeopleConsidered)
            {
                ListPerson.RemoveRange(MostPeopleConsidered, ListPerson.Count - MostPeopleConsidered);
            }

            return ListPerson;
        }
    }
}
