using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A panel of the encounter that lists choices in a box above the hit point bars of the player's pane. A list taller than that room scrolls.
    /// </summary>
    public abstract class OverworldEncounterMenu : OverworldEncounterPanel
    {
        // The space between the box and the hit point bars under it.
        const int BottomMargin = 8;

        // What the bottom of the screen says about a choice, written when the choice is added. A choice may have none.
        private readonly Dictionary<ActionPanel, EncounterChoiceCard> DicCardByChoice;
        private readonly ScrollingChoiceList ShownChoices;

        protected OverworldEncounterMenu(string Name, PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base(Name, Owner, MapManager, Panels, Encounter, Character)
        {
            DicCardByChoice = new Dictionary<ActionPanel, EncounterChoiceCard>();
            ShownChoices = new ScrollingChoiceList(Owner, MapManager, this, ListNextChoice);
            BaseMenuX = ScrollingChoiceList.BoxLeft;
        }

        public void ClearChoices()
        {
            ShownChoices.Clear();
            DicCardByChoice.Clear();
        }

        public void AddDescribedChoice(ActionPanel Choice, EncounterChoiceCard Card)
        {
            AddChoiceToCurrentPanel(Choice);
            DicCardByChoice[Choice] = Card;
        }

        // The pinned choices are added after all the others.
        protected void AddPinnedChoice(ActionPanel Choice, EncounterChoiceCard Card)
        {
            AddDescribedChoice(Choice, Card);
            ShownChoices.PinLastChoice();
        }

        public bool HasChoices()
        {
            return ListNextChoice.Count > 0;
        }

        public bool HasHighlightedCard()
        {
            return ActionMenuCursor < ListNextChoice.Count && DicCardByChoice.ContainsKey(ListNextChoice[ActionMenuCursor]);
        }

        public EncounterChoiceCard GetHighlightedCard()
        {
            return DicCardByChoice[ListNextChoice[ActionMenuCursor]];
        }

        public string GetHighlightedName()
        {
            return ListNextChoice[ActionMenuCursor].ToString();
        }

        private int GetMenuBottom()
        {
            return HealthBars.GetRosterTop(Owner.Pane.Height, Encounter) - BottomMargin;
        }

        protected void KeepCursorReadable()
        {
            ShownChoices.KeepCursorReadable(GetMenuBottom());
        }

        public int GetMenuRight()
        {
            return BaseMenuX + ActionMenuWidth;
        }

        public bool IsMenuPointed()
        {
            return ShownChoices.IsBoxPointed();
        }

        protected void NavigateThroughShownChoices()
        {
            ShownChoices.Navigate(GetMenuBottom());
        }

        protected bool IsShownChoiceConfirmed()
        {
            return ShownChoices.IsChoiceConfirmed();
        }

        protected void ConfirmShownChoice()
        {
            if (IsShownChoiceConfirmed())
            {
                AddToPanelListAndSelect(ListNextChoice[ActionMenuCursor]);
                MapManager.sndConfirm.Play();
            }
        }

        public void DrawShownChoices(CustomSpriteBatch g)
        {
            if (HasChoices())
            {
                ShownChoices.Draw(g);
            }
        }
    }
}
