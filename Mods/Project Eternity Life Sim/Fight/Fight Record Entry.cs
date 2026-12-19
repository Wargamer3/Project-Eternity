using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A result line of a fight, with the rolls and the damage behind it and the combatants it concerns. An outcome lies one step
    /// under the action that brought it about.
    /// </summary>
    public sealed class FightRecordEntry
    {
        public readonly DateTime TimeLogged;
        public readonly int Round;
        public readonly List<string> ListDetail;
        public readonly List<PlayerCharacter> ListInvolved;
        public readonly CombatLogLine Line;
        public readonly int Indent;
        public readonly string Text;

        public FightRecordEntry(int Round, CombatLogLine Line, int Indent)
        {
            TimeLogged = DateTime.Now;
            this.Round = Round;
            this.Line = Line;
            this.Indent = Indent;
            Text = Line.GetPlainText();
            ListDetail = new List<string>();
            ListInvolved = new List<PlayerCharacter>();
        }

        public void AddInvolved(PlayerCharacter Combatant)
        {
            if (Combatant != null && !ListInvolved.Contains(Combatant))
            {
                ListInvolved.Add(Combatant);
            }
        }
    }
}
