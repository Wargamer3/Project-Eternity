using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell cast with several of its options at once, as two of the four powers of a mantle. Its choice names them all.
    public static class SpellOptions
    {
        private const string Separator = " + ";

        // True when the choice is the option, or names it among others.
        public static bool HasOption(string Choice, string Option)
        {
            return Array.IndexOf(Choice.Split(Separator), Option) >= 0;
        }

        // Every way to take that many of the options, in their order.
        public static List<string> GetCombinations(List<string> ListOption, int OptionCount)
        {
            List<string> ListCombination = new List<string>();
            if (ListOption.Count == 0)
            {
                return ListCombination;
            }

            AddCombinations(ListCombination, ListOption, new List<string>(), 0, OptionCount);
            return ListCombination;
        }

        private static void AddCombinations(List<string> ListCombination, List<string> ListOption, List<string> ListTaken, int FirstOption, int OptionCount)
        {
            if (ListTaken.Count == OptionCount)
            {
                ListCombination.Add(string.Join(Separator, ListTaken));
                return;
            }

            for (int O = FirstOption; O < ListOption.Count; O++)
            {
                ListTaken.Add(ListOption[O]);
                AddCombinations(ListCombination, ListOption, ListTaken, O + 1, OptionCount);
                ListTaken.RemoveAt(ListTaken.Count - 1);
            }
        }

        // Every way to take one option of each list, in their order.
        public static List<string> GetPairs(List<string> ListFirstOption, string[] ArraySecondOption)
        {
            List<string> ListPair = new List<string>();
            foreach (string FirstOption in ListFirstOption)
            {
                foreach (string SecondOption in ArraySecondOption)
                {
                    ListPair.Add(FirstOption + Separator + SecondOption);
                }
            }

            return ListPair;
        }

        // True when the two choices have all their options in common but one.
        public static bool DiffersByOne(string Choice, string OtherChoice)
        {
            string[] ArrayOption = Choice.Split(Separator);
            int SharedCount = 0;
            foreach (string Option in ArrayOption)
            {
                if (HasOption(OtherChoice, Option))
                {
                    SharedCount++;
                }
            }

            return SharedCount == ArrayOption.Length - 1;
        }
    }
}
