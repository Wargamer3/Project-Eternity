using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A menu outside of an encounter whose list can be taller than the player's pane. Its box ends above the hit points of the controlled character.
    /// </summary>
    public abstract class ActionPanelScrollingMenu : ActionPanelLifeSimPlayer
    {
        // The space between the box and the hit points under it.
        const int BottomMargin = 8;

        private readonly ScrollingChoiceList ShownChoices;

        protected ActionPanelScrollingMenu(string Name, PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(Name, Owner, MapManager, ListActionMenuChoice, true)
        {
            ShownChoices = new ScrollingChoiceList(Owner, MapManager, this, ListNextChoice);
            BaseMenuX = ScrollingChoiceList.BoxLeft;
        }

        // A menu fills its list again each time it comes back to the front.
        protected void ClearChoices()
        {
            ShownChoices.Clear();
        }

        // The people a menu lists can leave while a panel is open over it, so the cursor can be past the last line until the next update.
        protected ActionPanel GetHighlightedChoice()
        {
            return ListNextChoice[Math.Min(ActionMenuCursor, ListNextChoice.Count - 1)];
        }

        private int GetMenuBottom()
        {
            return HealthBars.GetControlledBarTop(Owner.Pane.Height) - BottomMargin;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            // The list can be empty: in a world with a single town, there is no other town to send something to.
            if (ListNextChoice.Count == 0)
            {
                return;
            }

            ShownChoices.Navigate(GetMenuBottom());
            if (ShownChoices.IsChoiceConfirmed())
            {
                AddToPanelListAndSelect(ListNextChoice[ActionMenuCursor]);
                MapManager.sndConfirm.Play();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (ListNextChoice.Count > 0)
            {
                ShownChoices.KeepCursorReadable(GetMenuBottom());
                ShownChoices.Draw(g);
            }
        }
    }
}
