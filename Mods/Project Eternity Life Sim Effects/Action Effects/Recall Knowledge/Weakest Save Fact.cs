using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which save of a creature is its weakest.
    public static class WeakestSaveFact
    {
        private static readonly string[] ArraySaveName = { "Fortitude", "Reflex", "Will" };

        public static string GetAnswer(PlayerCharacter Creature)
        {
            return DescribeSaves(GetWeakestSaves(Creature));
        }

        // One of its other saves, or any save of a creature whose saves are all the same.
        public static string GetFalseAnswer(PlayerCharacter Creature)
        {
            List<string> ListWeakestSave = GetWeakestSaves(Creature);
            List<string> ListFalseSave = new List<string>();
            foreach (string SaveName in ArraySaveName)
            {
                if (ListWeakestSave.Count == ArraySaveName.Length || !ListWeakestSave.Contains(SaveName))
                {
                    ListFalseSave.Add(SaveName);
                }
            }

            List<string> ListBelievedSave = new List<string>();
            ListBelievedSave.Add(ListFalseSave[RandomHelper.Next(ListFalseSave.Count)]);
            return DescribeSaves(ListBelievedSave);
        }

        private static string DescribeSaves(List<string> ListSaveName)
        {
            if (ListSaveName.Count == ArraySaveName.Length)
            {
                return "Its saves are all as strong.";
            }

            if (ListSaveName.Count > 1)
            {
                return "Its weakest saves are " + CreatureFacts.JoinWords(ListSaveName) + ".";
            }

            return "Its weakest save is " + ListSaveName[0] + ".";
        }

        private static List<string> GetWeakestSaves(PlayerCharacter Creature)
        {
            int[] ArraySaveModifier = { Creature.Combat.Fortitude, Creature.Combat.Reflex, Creature.Combat.Will };
            int LowestModifier = Math.Min(ArraySaveModifier[0], Math.Min(ArraySaveModifier[1], ArraySaveModifier[2]));
            List<string> ListWeakestSave = new List<string>();
            for (int S = 0; S < ArraySaveName.Length; S++)
            {
                if (ArraySaveModifier[S] == LowestModifier)
                {
                    ListWeakestSave.Add(ArraySaveName[S]);
                }
            }

            return ListWeakestSave;
        }
    }
}
