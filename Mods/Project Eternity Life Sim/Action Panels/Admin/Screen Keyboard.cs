using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keys laid out as editor buttons, for typing names and numbers with the gamepad's cursor or focus. Show returns the text once OK
    // is pressed, or null after Cancel, like the system keyboard prompt it stands in for.
    public sealed class ScreenKeyboard
    {
        public const string SpaceKey = "Space";
        public const string BackKey = "Back";
        public const string CaseKey = "Aa";
        public const string ClearKey = "Clear";
        public const string ConfirmKey = "OK";
        public const string CancelKey = "Cancel";

        public string Title;
        public string Description;
        public string Text;
        public bool Numeric;
        public bool Lowercase;
        // The keys of the open layout, row by row; a button's value is its index in the flattened list.
        public readonly List<List<string>> ListKeyRows;
        public readonly List<string> ListKeys;
        TaskCompletionSource<string> PendingText;

        public ScreenKeyboard()
        {
            Title = string.Empty;
            Description = string.Empty;
            Text = string.Empty;
            ListKeyRows = new List<List<string>>();
            ListKeys = new List<string>();
        }

        public bool IsOpen()
        {
            return PendingText != null;
        }

        public Task<string> Show(string Title, string Description, string DefaultText, bool Numeric)
        {
            this.Title = Title;
            this.Description = Description;
            this.Numeric = Numeric;
            Text = DefaultText;
            Lowercase = true;
            PendingText = new TaskCompletionSource<string>();
            BuildKeys();
            return PendingText.Task;
        }

        void BuildKeys()
        {
            ListKeyRows.Clear();
            ListKeys.Clear();
            if (Numeric)
            {
                AddRow("7 8 9");
                AddRow("4 5 6");
                AddRow("1 2 3");
                AddRow("- 0 .");
                AddRow(BackKey + " " + ClearKey);
            }
            else
            {
                AddRow("1 2 3 4 5 6 7 8 9 0");
                AddRow("q w e r t y u i o p");
                AddRow("a s d f g h j k l '");
                AddRow("z x c v b n m - . ,");
                AddRow(CaseKey + " " + SpaceKey + " " + BackKey + " " + ClearKey);
            }
            AddRow(ConfirmKey + " " + CancelKey);
        }

        void AddRow(string Keys)
        {
            List<string> ListRow = new List<string>(Keys.Split(' '));
            ListKeyRows.Add(ListRow);
            ListKeys.AddRange(ListRow);
        }

        // The label a key shows, upper case when the keyboard types capitals.
        public string GetKeyLabel(string Key)
        {
            if (Key.Length == 1 && !Lowercase)
            {
                return Key.ToUpperInvariant();
            }
            return Key;
        }

        public void Press(int KeyIndex)
        {
            string Key = ListKeys[KeyIndex];
            switch (Key)
            {
                case SpaceKey:
                    Text += " ";
                    break;

                case BackKey:
                    if (Text.Length > 0)
                    {
                        Text = Text.Substring(0, Text.Length - 1);
                    }
                    break;

                case ClearKey:
                    Text = string.Empty;
                    break;

                case CaseKey:
                    Lowercase = !Lowercase;
                    break;

                case ConfirmKey:
                    Finish(Text);
                    break;

                case CancelKey:
                    Finish(null);
                    break;

                default:
                    Text += GetKeyLabel(Key);
                    break;
            }
        }

        public void Cancel()
        {
            Finish(null);
        }

        void Finish(string Result)
        {
            TaskCompletionSource<string> Finished = PendingText;
            PendingText = null;
            Finished.SetResult(Result);
        }
    }
}
