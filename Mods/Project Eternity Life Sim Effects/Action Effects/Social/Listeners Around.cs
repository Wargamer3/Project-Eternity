using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Those who hear what someone says to the person in front of them, the nearest first.
    public static class ListenersAround
    {
        private const float HearingMeters = 9f;

        // The listener the words are for comes first. Count: how many people the speaker can talk round at once.
        public static List<PlayerCharacter> GetListeners(Conversation Talk, int Count)
        {
            List<PlayerCharacter> ListListener = new List<PlayerCharacter>();
            foreach (MapInfo LoadedChunk in ChunkCross.Maps)
            {
                foreach (PlayerCharacter Person in LoadedChunk.People)
                {
                    if (Person != Talk.Listener && Conversation.CanBegin(Talk.Speaker, Person) && GetDistance(Talk.Speaker, Person) <= PracticeMath.UnitsPerMeter * HearingMeters
                        && ConditionRules.SeesCreature(Person, Talk.Speaker))
                    {
                        AddByDistance(ListListener, Talk.Speaker, Person);
                    }
                }
            }

            ListListener.Insert(0, Talk.Listener);
            if (ListListener.Count > Count)
            {
                ListListener.RemoveRange(Count, ListListener.Count - Count);
            }

            return ListListener;
        }

        private static void AddByDistance(List<PlayerCharacter> ListListener, PlayerCharacter Speaker, PlayerCharacter Person)
        {
            int Index = 0;
            while (Index < ListListener.Count && GetDistance(Speaker, ListListener[Index]) <= GetDistance(Speaker, Person))
            {
                Index++;
            }

            ListListener.Insert(Index, Person);
        }

        private static float GetDistance(PlayerCharacter Speaker, PlayerCharacter Person)
        {
            return Vector3.Distance(Speaker.Position, ChunkOrigin.Rebase(Person.Position, Person.SharedMapContex.CurrentMapInfo, Speaker.SharedMapContex.CurrentMapInfo));
        }
    }
}
