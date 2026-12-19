using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A combat decision of the AI: every behavior it weighed, the one it chose and the steps it planned with it.
    /// </summary>
    public sealed class FightAIDecisionRecord
    {
        public readonly DateTime TimeLogged;
        public readonly int Round;
        public readonly PlayerCharacter Decider;
        public readonly int ActionsLeft;
        public readonly AIDecisionTrace Decision;
        public readonly List<string> ListPlannedStep;

        public FightAIDecisionRecord(int Round, PlayerCharacter Decider, AIDecisionTrace Decision)
        {
            TimeLogged = DateTime.Now;
            this.Round = Round;
            this.Decider = Decider;
            this.Decision = Decision;
            ActionsLeft = Decider.Combat.ActionsLeft;
            ListPlannedStep = new List<string>();
        }
    }
}
