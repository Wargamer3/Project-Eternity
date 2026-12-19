using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class FightBehavior : LifeSimBehavior
    {
        public PlayerCharacter Target;
        public float ThreatRadius = 48f;

        public FightBehavior()
            : base("Fight", "Fight")
        {
        }

        public override AIBehavior Copy()
        {
            FightBehavior Clone = new FightBehavior();
            CopyTo(Clone);
            Clone.Target = Target;
            Clone.ThreatRadius = ThreatRadius;
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (!Engaged())
            {
                return new List<AutomatedAction>();
            }

            Vector3 Stand = FightStand.Choose(Params.Owner, Target);
            List<AutomatedAction> ListSteps = LifePlan.GoTo(Params.Owner, Params.CurrentMapInfo, Stand);
            ListSteps.Add(new StrikeStep(Params.Owner, Target));
            return StanceSequence.Splice(Params.Owner.Movement.CurrentPose, ListSteps);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            PlayerCharacter SelectedCharacter;

            if (Params == null)
            {
                SelectedCharacter = null;
            }
            else
            {
                SelectedCharacter = Params.Owner;
            }

            if (FightStand.TasteOf(SelectedCharacter) == CombatTaste.Snipe)
            {
                Precision = 1;
            }
            else
            {
                Precision = 0;
            }
            if (Engaged())
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
            if (Engaged())
            {
                Urgency = CharacterAI.ShortTermUrgencyMargin;
            }
            else
            {
                Urgency = 0;
            }
        }

        public override bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            if (!Engaged())
            {
                return false;
            }

            Point = FightStand.Choose(Params.Owner, Target);
            return true;
        }

        bool Engaged()
        {
            if (Params == null || Params.Owner == null || Target == null)
            {
                return false;
            }

            return CombatFrame.Distance(Params.Owner, Target) <= ThreatRadius;
        }
    }

    public class StrikeStep : LifeSimStep
    {
        public Pose PoseAtHit;
        private readonly PlayerCharacter Target;
        private bool Struck;

        public StrikeStep(PlayerCharacter Owner, PlayerCharacter Target)
            : base("Strike", Owner, 0.3)
        {
            this.Target = Target;
        }

        public override void OnStarted()
        {
            PoseAtHit = Owner.Movement.CurrentPose;
            Struck = false;
        }

        public override bool Update(GameTime gameTime)
        {
            if (!Struck)
            {
                PoseAtHit = Owner.Movement.CurrentPose;
                Struck = true;
            }

            return base.Update(gameTime);
        }

        protected override void OnFinished()
        {
            if (Target == null || Owner == null)
            {
                return;
            }

            string Result;
            LifeSimCombatOperations.TryBeginRealTimeStrike(Owner, Target, 0.3, out Result);
        }

        protected override AutomatedAction Copy()
        {
            return new StrikeStep(Owner, Target);
        }
    }
}
