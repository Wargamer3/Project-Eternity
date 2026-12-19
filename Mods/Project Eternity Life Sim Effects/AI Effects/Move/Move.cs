using System.ComponentModel;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A way of travelling to the Move objective. A behavior that must travel sets the objective and asks for the plan of the Move goal;
    /// the way of travelling with the highest weight answers.
    /// </summary>
    public abstract class MovementBehavior : LifeSimBehavior
    {
        public const string MoveGoal = CharacterAI.MoveGoal;

        protected MovementBehavior(string BehaviorName)
            : base(MoveGoal, BehaviorName)
        {
        }

        protected bool HasDestination()
        {
            return Params.Owner.AI.GetObjective(CharacterAI.MoveGoal) != null;
        }

        protected Vector3 GetDestinationPosition()
        {
            return (Vector3)Params.Owner.AI.GetObjective(CharacterAI.MoveGoal);
        }

        // Null when the destination is in the chunk the character stands in.
        protected MapInfo GetDestinationChunk()
        {
            return (MapInfo)Params.Owner.AI.GetObjective(CharacterAI.MoveChunkObjective);
        }
    }

    public class WalkToPositionBehavior : MovementBehavior
    {
        public const int WalkWeight = 2;
        private const string WalkToPositionBehaviorName = "Walk To Position";

        public WalkToPositionBehavior()
            : base(WalkToPositionBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            WalkToPositionBehavior Clone = new WalkToPositionBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return LifePlan.PlanRoute(Params.Owner, GetDestinationChunk(), GetDestinationPosition(), false, FollowPath.KeepOwnPace);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (HasDestination())
            {
                EligibilityWeight = WalkWeight;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }
    }

    public class RunToPositionBehavior : MovementBehavior
    {
        public const int HurriedWeight = 3;
        public const int UnhurriedWeight = 1;
        private const string RunToPositionBehaviorName = "Run To Position";

        public RunToPositionBehavior()
            : base(RunToPositionBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            RunToPositionBehavior Clone = new RunToPositionBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return LifePlan.PlanRoute(Params.Owner, GetDestinationChunk(), GetDestinationPosition(), true, FollowPath.KeepOwnPace);
        }

        // Running wins over walking when the objective is urgent or a personality prefers running.
        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (!HasDestination())
            {
                EligibilityWeight = 0;
            }
            else if (Params.Owner.Navigation.PrefersRunning())
            {
                EligibilityWeight = HurriedWeight;
            }
            else
            {
                EligibilityWeight = UnhurriedWeight;
            }
        }
    }

    public class TiptoeBehavior : MovementBehavior
    {
        public const float Pace = 0.45f;
        public const int TiptoeWeight = 1;
        private const string TiptoeBehaviorName = "Tiptoe";

        public TiptoeBehavior()
            : base(TiptoeBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            TiptoeBehavior Clone = new TiptoeBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return LifePlan.PlanRoute(Params.Owner, GetDestinationChunk(), GetDestinationPosition(), false, Pace);
        }

        // Below walking: a weight adjustment or a personality brings it forward.
        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (HasDestination())
            {
                EligibilityWeight = TiptoeWeight;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }
    }

    public class DriveBehavior : MovementBehavior
    {
        public const int DriveWeight = 4;
        private const string DriveBehaviorName = "Drive";
        private const string CarTag = "Car";
        private float _MinimumDistance = 640f;

        public DriveBehavior()
            : base(DriveBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            DriveBehavior Clone = new DriveBehavior();
            CopyTo(Clone);
            Clone._MinimumDistance = _MinimumDistance;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_MinimumDistance);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _MinimumDistance = BR.ReadSingle();
        }

        // Walks to the car the owner knows about, then drives it to the destination.
        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Driver = Params.Owner;
            BelievedObject KnownCar = Driver.AI.Belief.FindTagged(CarTag);
            List<AutomatedAction> ListStep = LifePlan.PlanRoute(Driver, KnownCar.Chunk, KnownCar.LocalPosition, false, FollowPath.KeepOwnPace);

            ListStep.Add(new DriveLegAction(Driver, GetDestinationPosition()));
            return ListStep;
        }

        // The drive is a straight leg inside the chunk the driver stands in, so it only answers for a far destination of that chunk.
        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (!HasDestination() || Params.Owner.AI.Belief.FindTagged(CarTag) == null)
            {
                return;
            }

            MapInfo DestinationChunk = GetDestinationChunk();
            if (DestinationChunk != null && DestinationChunk != Params.CurrentMapInfo)
            {
                return;
            }

            if (Vector3.Distance(Params.Owner.Position, GetDestinationPosition()) >= _MinimumDistance)
            {
                EligibilityWeight = DriveWeight;
            }
        }

        #region Properties

        [Category("Driving")]
        [Description("Shortest trip, in world units, the character takes the car for.")]
        [DefaultValue(640f)]
        public float MinimumDistance
        {
            get
            {
                return _MinimumDistance;
            }

            set
            {
                _MinimumDistance = value;
            }
        }

        #endregion
    }
}
