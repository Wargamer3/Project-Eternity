using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ClassBonus
    {
        public const float ExtraSpeed = 1.25f;
        public const float FasterSwim = 1.6f;
        public const float FasterWallRun = 1.35f;

        public static void ApplyExtraSpeed(PlayerCharacter Character)
        {
            if (Character == null)
            {
                return;
            }

            Character.Movement.MovePace = ExtraSpeed;
        }

        public static void ApplyExtraJump(PlayerCharacter Character)
        {
            if (Character == null || Character.Movement.Body == null)
            {
                return;
            }

            Character.Movement.Body.CanJump = true;
        }

        public static void ApplyFasterSwim(PlayerCharacter Character)
        {
            if (Character == null || Character.Movement.Body == null)
            {
                return;
            }

            Character.Movement.Body.CanSwim = true;
            Character.Movement.SwimPace = FasterSwim;
        }

        public static void ApplyFasterWallRun(PlayerCharacter Character)
        {
            if (Character == null || Character.Movement.Body == null)
            {
                return;
            }

            Character.Movement.Body.CanWallRun = true;
            Character.Movement.WallRunPace = FasterWallRun;
        }
    }

    static class DeployablePlan
    {
        public static List<AutomatedAction> Build(PlayerCharacter Owner, MatchFacts Match, Vector3 Place, string Tag, WorldMarkerKind Kind, int Cost, float CutRadius, bool HasTraversal = false,
            Traversal TraversalKind = Traversal.JumpPad, Vector3 TraversalEnd = default)
        {
            if (Owner == null || Match == null || Match.Points < Cost)
            {
                return new List<AutomatedAction>();
            }

            List<AutomatedAction> ListSteps = LifePlan.GoTo(Owner, Owner.SharedMapContex.CurrentMapInfo, Place);
            ListSteps.Add(new PlaceDeployableStep(Owner, Match, Owner.SharedMapContex.CurrentMapInfo, Place, Tag, Kind, Cost, CutRadius, HasTraversal, TraversalKind, TraversalEnd));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }
    }

    public abstract class SpendBehavior : LifeSimBehavior
    {
        public MatchFacts Match;
        public Vector3 Place;
        protected readonly string TagName;
        protected abstract WorldMarkerKind MarkerKind { get; }
        protected virtual float Radius
        {
            get
            {
                return 0f;
            }
        }

        protected SpendBehavior(string Name, string TagName)
            : base(Name, Name)
        {
            this.TagName = TagName;
        }

        protected abstract int CostOf(MatchFacts Match);

        public override AIBehavior Copy()
        {
            SpendBehavior Clone = (SpendBehavior)Activator.CreateInstance(GetType());
            CopyTo(Clone);
            Clone.Match = Match;
            Clone.Place = Place;
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (!CanAfford())
            {
                return new List<AutomatedAction>();
            }

            return DeployablePlan.Build(Params.Owner, Match, Place, TagName, MarkerKind, CostOf(Match), Radius);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (CanAfford() && MatchRole.Accepts(Params.Owner, BehaviorName))
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        protected bool CanAfford()
        {
            return Params != null && Params.Owner != null && Match != null && Match.Points >= CostOf(Match);
        }
    }
}
