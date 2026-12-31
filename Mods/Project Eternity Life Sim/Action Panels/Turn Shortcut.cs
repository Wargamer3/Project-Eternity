using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something a character can have among the shortcuts of its turn: what is saved for it, how it is called and what it does.
    public sealed class TurnShortcut
    {
        public readonly string Key;
        public readonly string Name;
        public readonly EncounterChoiceCard Card;
        // The line of the turn menu that does it, null when the menu doesn't list it now.
        private readonly ActionPanel MenuLine;

        public TurnShortcut(string Key, string Name, EncounterChoiceCard Card, ActionPanel MenuLine)
        {
            this.Key = Key;
            this.Name = Name;
            this.Card = Card;
            this.MenuLine = MenuLine;
        }

        public bool IsUsable()
        {
            return MenuLine != null && MenuLine.IsEnabled;
        }

        public ActionPanel GetMenuLine()
        {
            return MenuLine;
        }

        public ChoiceWheelSlice CreateSlice()
        {
            int ActionCount = 0;
            string Note = string.Empty;
            if (Card.Cost == EncounterChoiceCard.Costs.Actions)
            {
                ActionCount = Card.ActionCount;
            }
            else if (Card.Cost == EncounterChoiceCard.Costs.Free)
            {
                Note = "Free";
            }
            else if (Card.Cost == EncounterChoiceCard.Costs.Reaction)
            {
                Note = "Reaction";
            }

            return new ChoiceWheelSlice(Name, Note, ActionCount, IsUsable(), 0f);
        }
    }
}
