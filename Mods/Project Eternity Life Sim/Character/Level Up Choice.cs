using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LevelUpChoiceOption
    {
        public readonly string Value;
        public readonly string Label;

        public LevelUpChoiceOption(string Value, string Label)
        {
            this.Value = Value;
            this.Label = Label;
        }

        public override string ToString()
        {
            return Label;
        }
    }

    // A choice a trait offers to the character: its name, saved with the selection, and what the selection can be.
    public sealed class LevelUpChoice
    {
        public const int MaximumTextLength = 64;

        public readonly string Name;
        public readonly List<LevelUpChoiceOption> ListOption;
        // A choice typed by the player instead of picked among options, and the texts it cannot reuse.
        public readonly bool UsesText;
        public readonly List<string> ListReservedText;
        // What the player must do before the choice has options. Empty when nothing is missing.
        public string Instruction;

        public LevelUpChoice(string Name)
        {
            this.Name = Name;
            ListOption = new List<LevelUpChoiceOption>();
            ListReservedText = new List<string>();
            Instruction = string.Empty;
        }

        public LevelUpChoice(string Name, List<string> ListReservedText)
        {
            this.Name = Name;
            this.ListReservedText = ListReservedText;
            ListOption = new List<LevelUpChoiceOption>();
            UsesText = true;
            Instruction = string.Empty;
        }

        // How the selection is shown. "None" for a choice not made yet.
        public string GetLabel(string Selection)
        {
            foreach (LevelUpChoiceOption ActiveOption in ListOption)
            {
                if (ActiveOption.Value == Selection)
                {
                    return ActiveOption.Label;
                }
            }

            return "None";
        }

        public bool Allows(string Selection)
        {
            if (UsesText)
            {
                return AllowsText(Selection);
            }

            foreach (LevelUpChoiceOption ActiveOption in ListOption)
            {
                if (ActiveOption.Value == Selection)
                {
                    return true;
                }
            }

            return false;
        }

        private bool AllowsText(string Selection)
        {
            if (string.IsNullOrWhiteSpace(Selection) || Selection.Length > MaximumTextLength || Selection != Selection.Trim())
            {
                return false;
            }

            foreach (char Letter in Selection)
            {
                if (char.IsControl(Letter))
                {
                    return false;
                }
            }

            foreach (string ReservedText in ListReservedText)
            {
                if (string.Equals(ReservedText, Selection, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
