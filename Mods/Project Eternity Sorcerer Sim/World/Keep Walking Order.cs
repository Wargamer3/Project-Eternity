using System.Collections.Generic;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The standing order of a creature that has nothing to do in the world but follow the way chosen for it.
    /// </summary>
    public sealed class KeepWalkingOrder : LifeSimBehavior
    {
        public const string WalkGoal = "Keep Walking";
        private const string BehaviorName = "Keep Walking";

        private readonly PlayerCharacter Walker;
        private readonly WalkedWay Way;

        public KeepWalkingOrder(PlayerCharacter Walker, WalkedWay Way)
            : base(WalkGoal, BehaviorName)
        {
            this.Walker = Walker;
            this.Way = Way;
        }

        // For as long as the creature is in the world.
        public static void Give(PlayerCharacter Walker, WalkedWay Way)
        {
            AIObjective WalkOrder = new AIObjective();
            WalkOrder.GoalName = WalkGoal;
            WalkOrder.ChosenBehavior = new KeepWalkingOrder(Walker, Way);
            WalkOrder.IsStandingOrder = true;
            Walker.Orders.CommitBottom(WalkOrder);
        }

        // The creature is about to leave the world, and every order with it.
        public static void TakeBack(PlayerCharacter Walker)
        {
            while (Walker.Orders.TopObjective() != null)
            {
                Walker.Orders.PopTopObjective();
            }
        }

        public override AIBehavior Copy()
        {
            KeepWalkingOrder Clone = new KeepWalkingOrder(Walker, Way);
            CopyTo(Clone);
            return Clone;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 1;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            ListStep.Add(new WalkAlongWay(Walker, Way));
            return ListStep;
        }
    }
}
