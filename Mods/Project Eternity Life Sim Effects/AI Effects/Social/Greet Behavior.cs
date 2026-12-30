using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A person greets someone they like who comes by.
    /// </summary>
    public sealed class GreetBehavior : ReactionBehavior
    {
        private const string GreetGoalName = "Greet";
        private const string GreetBehaviorName = "Greet Friends";

        public GreetBehavior()
            : base(GreetGoalName, GreetBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            GreetBehavior Clone = new GreetBehavior();
            CopyReaction(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            PlayerCharacter SeenPerson = GetSeenPerson();
            if (SeenPerson != null)
            {
                ListStep.Add(CreateReaction(SeenPerson));
            }

            return ListStep;
        }

        protected override bool ReactsTo(Attitudes Attitude)
        {
            return Attitude >= Attitudes.Friendly;
        }
    }
}
