using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures a character remembers for a time, each under the name of what it saw them do, as casting a spell.
    public sealed class RememberedCreatures
    {
        private readonly Dictionary<string, Dictionary<PlayerCharacter, double>> DicEndHourByCreatureByMemory;

        public RememberedCreatures()
        {
            DicEndHourByCreatureByMemory = new Dictionary<string, Dictionary<PlayerCharacter, double>>();
        }

        // EndHour: the hour of the world at which the character forgets.
        public void Remember(string MemoryName, PlayerCharacter Creature, double EndHour)
        {
            if (!DicEndHourByCreatureByMemory.ContainsKey(MemoryName))
            {
                DicEndHourByCreatureByMemory.Add(MemoryName, new Dictionary<PlayerCharacter, double>());
            }

            DicEndHourByCreatureByMemory[MemoryName][Creature] = EndHour;
        }

        public bool Remembers(string MemoryName, PlayerCharacter Creature, double CurrentHour)
        {
            if (!DicEndHourByCreatureByMemory.ContainsKey(MemoryName))
            {
                return false;
            }

            double EndHour;
            return DicEndHourByCreatureByMemory[MemoryName].TryGetValue(Creature, out EndHour) && CurrentHour < EndHour;
        }
    }
}
