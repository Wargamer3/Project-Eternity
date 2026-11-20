using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class MovementBehavior : LifeSimBehavior
    {
        public const string MoveGoal = "Move";
        public const string MoveDistance = "Distance";

        public MovementBehavior()
            : base(MoveGoal, MoveGoal)
        {
            UpdatePrecondition(string.Empty, null);
        }

        public static List<AutomatedAction> Follow(LifeSimCharacterParams Params, Vector3 EndPosition, bool Hurried, float Pace = 1f)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Params == null || Params.Owner == null)
            {
                return ListSteps;
            }

            Params.Owner.Movement.MovePace = Pace;

            Vector3 Goal = EndPosition;
            object Stored = Params.Owner.AI.GetObjective(MoveGoal);
            if (Stored is Vector3 Place)
            {
                Goal = Place;
            }

            FollowPath Path = Params.Owner.Navigation.PlanPath(Params.CurrentMapInfo, Goal, Hurried);
            if (Path.Segments.Count == 0)
            {
                return ListSteps;
            }

            ListSteps.Add(Path);
            return ListSteps;
        }
    }

    public class WalkToPositionBehavior : LifeSimBehavior
    {
        private const string WalkToPositionBehaviorName = "Walk To Position";

        private Vector3 EndPosition;

        public WalkToPositionBehavior()
            : base(MovementBehavior.MoveGoal, WalkToPositionBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            WalkToPositionBehavior Clone = new WalkToPositionBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            int CharacterSpeed = Params.Owner.DicExtraStatByName["Speed"];
            Vector3 Direction = Vector3.Normalize(EndPosition - Params.Owner.Position);
            //Owner.Position += Direction;
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (!HasDestination())
            {
                return new List<AutomatedAction>();
            }

            return MovementBehavior.Follow(Params, EndPosition, false);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            object ObjectivePosition;
            if (Params == null || Params.Owner == null)
            {
                ObjectivePosition = null;
            }
            else
            {
                ObjectivePosition = Params.Owner.AI.GetObjective(MovementBehavior.MoveGoal);
            }
            if (!(ObjectivePosition is Vector3))
            {
                EligibilityWeight = 0;
                return;
            }

            EndPosition = (Vector3)ObjectivePosition;
            EligibilityWeight = 1;
        }

        bool HasDestination()
        {
            if (Params == null || Params.Owner == null)
            {
                return false;
            }

            return Params.Owner.AI.GetObjective(MovementBehavior.MoveGoal) is Vector3;
        }
    }

    public class RunToPositionBehavior : LifeSimBehavior
    {
        private const string RunToPositionBehaviorName = "Run To Position";

        private Vector3 EndPosition;

        public RunToPositionBehavior()
            : base(MovementBehavior.MoveGoal, RunToPositionBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            RunToPositionBehavior Clone = new RunToPositionBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || !(Params.Owner.AI.GetObjective(MovementBehavior.MoveGoal) is Vector3))
            {
                return new List<AutomatedAction>();
            }

            return MovementBehavior.Follow(Params, EndPosition, true);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            object ObjectivePosition;
            if (Params == null || Params.Owner == null)
            {
                ObjectivePosition = null;
            }
            else
            {
                ObjectivePosition = Params.Owner.AI.GetObjective(MovementBehavior.MoveGoal);
            }
            if (!(ObjectivePosition is Vector3 Destination))
            {
                EligibilityWeight = 0;
                return;
            }

            EndPosition = Destination;
            EligibilityWeight = 1;
        }
    }

    public class TiptoeBehavior : LifeSimBehavior
    {
        public const float Pace = 0.45f;
        private const string TiptoeBehaviorName = "Tiptoe";

        public TiptoeBehavior()
            : base(MovementBehavior.MoveGoal, TiptoeBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            TiptoeBehavior Clone = new TiptoeBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return MovementBehavior.Follow(Params, Vector3.Zero, false, Pace);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Params.Owner.AI.GetObjective(MovementBehavior.MoveGoal) == null)
            {
                EligibilityWeight = 0;
                return;
            }

            EligibilityWeight = 1;
        }
    }

    public class DriveBehavior : LifeSimBehavior
    {
        private const string DriveBehaviorName = "Drive";

        public DriveBehavior()
            : base(MovementBehavior.MoveGoal, DriveBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            DriveBehavior Clone = new DriveBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null)
            {
                return new List<AutomatedAction>();
            }

            Params.Owner.Movement.MovePace = 1f;
            object Stored = Params.Owner.AI.GetObjective(MovementBehavior.MoveGoal);
            Vector3 Goal;
            if (Stored is Vector3 Place)
            {
                Goal = Place;
            }
            else
            {
                Goal = Vector3.Zero;
            }
            return LifePlan.Drive(Params.Owner, Goal);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Params.Owner.AI.Belief == null)
            {
                EligibilityWeight = 0;
                return;
            }

            if (Params.Owner.AI.GetObjective(MovementBehavior.MoveGoal) == null || Params.Owner.AI.Belief.FindTagged("Car") == null)
            {
                EligibilityWeight = 0;
                return;
            }

            EligibilityWeight = 2;
        }
    }
}
