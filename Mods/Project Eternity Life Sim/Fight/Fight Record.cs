using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One fight as it was played, kept in memory after it ends: each result line with the rolls behind it, and each decision the AI made.
    /// </summary>
    public sealed class FightRecord
    {
        public readonly DateTime StartTime;
        public readonly List<PlayerCharacter> ListCombatant;
        public readonly List<FightRecordEntry> ListEntry;
        public readonly List<FightAIDecisionRecord> ListAIDecision;
        // Numbered from 1 in the order the fights started, once the encounter manager keeps the record.
        public int Number;
        public bool Ended;

        public FightRecord()
        {
            StartTime = DateTime.Now;
            ListCombatant = new List<PlayerCharacter>();
            ListEntry = new List<FightRecordEntry>();
            ListAIDecision = new List<FightAIDecisionRecord>();
        }

        public void AddCombatant(PlayerCharacter Combatant)
        {
            if (!ListCombatant.Contains(Combatant))
            {
                ListCombatant.Add(Combatant);
            }
        }

        // The name the fight gives the combatant: its name, with its rank among the combatants of the same name when there are several.
        public string GetCombatantName(PlayerCharacter Combatant)
        {
            int SameNameCount = 0;
            int Rank = 0;
            foreach (PlayerCharacter RecordedCombatant in ListCombatant)
            {
                if (RecordedCombatant.Name != Combatant.Name)
                {
                    continue;
                }

                SameNameCount++;
                if (RecordedCombatant == Combatant)
                {
                    Rank = SameNameCount;
                }
            }

            if (SameNameCount > 1)
            {
                return Combatant.Name + " " + Rank;
            }

            return Combatant.Name;
        }

        public string GetTitle()
        {
            string Title = "Fight " + Number + "    " + StartTime.ToString("HH:mm:ss") + "    ";
            for (int C = 0; C < ListCombatant.Count; C++)
            {
                if (C > 0)
                {
                    Title += ", ";
                }
                Title += GetCombatantName(ListCombatant[C]);
            }

            if (!Ended)
            {
                Title += "    (in progress)";
            }
            return Title;
        }
    }
}
