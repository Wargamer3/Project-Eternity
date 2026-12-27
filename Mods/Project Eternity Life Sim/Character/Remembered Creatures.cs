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

        public void Forget(string MemoryName, PlayerCharacter Creature)
        {
            if (DicEndHourByCreatureByMemory.ContainsKey(MemoryName))
            {
                DicEndHourByCreatureByMemory[MemoryName].Remove(Creature);
            }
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

        // True when the character still remembers the creature, or another one of the same entry of the bestiary.
        public bool RemembersKind(string MemoryName, PlayerCharacter Creature, double CurrentHour)
        {
            if (!DicEndHourByCreatureByMemory.ContainsKey(MemoryName))
            {
                return false;
            }

            foreach (KeyValuePair<PlayerCharacter, double> Memory in DicEndHourByCreatureByMemory[MemoryName])
            {
                if (CurrentHour < Memory.Value && (Memory.Key == Creature || IsSameKind(Memory.Key, Creature)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSameKind(PlayerCharacter FirstCreature, PlayerCharacter SecondCreature)
        {
            BestiaryEntry FirstKind = FirstCreature.Combat.Creature;
            BestiaryEntry SecondKind = SecondCreature.Combat.Creature;
            return FirstKind != null && SecondKind != null && FirstKind.RelativePath == SecondKind.RelativePath;
        }
    }
}
