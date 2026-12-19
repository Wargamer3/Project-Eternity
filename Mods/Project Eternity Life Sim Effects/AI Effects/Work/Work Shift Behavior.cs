using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A townsperson whose shift is running walks to the post of the workplace and stays there.
    /// </summary>
    public class WorkShiftBehavior : LifeSimBehavior
    {
        private const string WorkGoalName = "Work";
        private const string WorkShiftBehaviorName = "Work Shift";
        // How close to the post counts as being there.
        private const float PostReach = 24f;
        private const double StaySeconds = 1d;
        // Above the needs and the tavern: the shift decides what the worker does.
        private const int ShiftWeight = 200;

        public WorkShiftBehavior()
            : base(WorkGoalName, WorkShiftBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            WorkShiftBehavior Clone = new WorkShiftBehavior();
            CopyTo(Clone);
            return Clone;
        }

        /// <summary>
        /// Walks to the post, or stays a moment longer when the worker already stands there.
        /// </summary>
        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Worker = Params.Owner;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            MapInfo PostChunk;
            Vector3 Post;
            if (!WorkSchedule.GetShiftPost(Worker, out PostChunk, out Post))
            {
                return ListStep;
            }

            if (IsAtPost(PostChunk, Post))
            {
                ListStep.Add(new WaitAction(Worker, StaySeconds));
                return ListStep;
            }

            if (!CharacterJourney.AppendTravelSteps(Worker, PostChunk, Post, ListStep, null, null, false))
            {
                return new List<AutomatedAction>();
            }

            return StanceSequence.Splice(Worker.Movement.CurrentPose, ListStep);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            PlayerCharacter Worker = Params.Owner;
            MapInfo PostChunk;
            Vector3 Post;
            if (!WorkSchedule.GetShiftPost(Worker, out PostChunk, out Post))
            {
                return;
            }

            if (IsAtPost(PostChunk, Post) || CharacterJourney.AppendTravelSteps(Worker, PostChunk, Post, new List<AutomatedAction>(), null, null, false))
            {
                EligibilityWeight = ShiftWeight;
            }
        }

        private bool IsAtPost(MapInfo PostChunk, Vector3 Post)
        {
            PlayerCharacter Worker = Params.Owner;
            Vector3 Feet = ChunkOrigin.Rebase(Worker.Position, Worker.SharedMapContex.CurrentMapInfo, PostChunk);

            return Vector2.Distance(new Vector2(Feet.X, Feet.Y), new Vector2(Post.X, Post.Y)) <= PostReach;
        }
    }
}
