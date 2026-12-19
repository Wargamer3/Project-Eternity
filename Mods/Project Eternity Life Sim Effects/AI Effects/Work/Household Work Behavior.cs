using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Fills the time nothing else asks for with the household work open to the character, then rests.
    /// </summary>
    public class HouseholdWorkBehavior : LifeSimBehavior
    {
        private const string HouseholdGoalName = "Household";
        private const string HouseholdWorkBehaviorName = "Household Work";

        private double _RestSeconds = 60d;

        public HouseholdWorkBehavior()
            : base(HouseholdGoalName, HouseholdWorkBehaviorName)
        {
            // Anything else the character can do wins a tie against it and interrupts it.
            Urgency = -CharacterAI.ShortTermUrgencyMargin;
        }

        public override AIBehavior Copy()
        {
            HouseholdWorkBehavior Clone = new HouseholdWorkBehavior();
            CopyTo(Clone);
            Clone.RestSeconds = RestSeconds;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(RestSeconds);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            RestSeconds = BR.ReadDouble();
        }

        /// <summary>
        /// The household work the character does now, then the rest before it looks for work again.
        /// </summary>
        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Worker = Params.Owner;
            List<AutomatedAction> ListStep = HouseholdMind.PlanWorkAI(Worker, Map.Home, Worker.SimHour);

            ListStep.Add(new WaitAction(Worker, RestSeconds));

            return ListStep;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Map == null || Map.Home == null || TownLife.Riding(Params.Owner))
            {
                return;
            }

            EligibilityWeight = 1;
        }

        #region Properties

        [Category("Behavior")]
        [Description("Seconds the character rests after the work before it looks for household work again.")]
        [DefaultValue(60d)]
        public double RestSeconds
        {
            get
            {
                return _RestSeconds;
            }

            set
            {
                _RestSeconds = value;
            }
        }

        #endregion
    }
}
