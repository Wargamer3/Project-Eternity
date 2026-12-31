using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A line of the turn menu that opens a list of its own beside it, such as the spells. The turn menu fills the list each time it lists its own choices and stays drawn under it.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterGroup : OverworldEncounterMenu
    {
        // The space between the turn menu and the list.
        const int MenuGap = 10;

        private readonly ActionPanelOverworldEncounter EncounterMenu;
        private readonly string Title;
        // What the bottom of the turn menu says about the line.
        private readonly string Description;

        public ActionPanelOverworldEncounterGroup(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActionPanelOverworldEncounter EncounterMenu, string Title, string Description)
            : base("OverworldEncounterGroup", Owner, MapManager, Panels, Encounter, Character)
        {
            this.EncounterMenu = EncounterMenu;
            this.Title = Title;
            this.Description = Description;
        }

        public override void OnSelect()
        {
            EncounterMenu.OnSelect();
            if (!HasChoices())
            {
                RemoveFromPanelList(this);
                return;
            }

            BaseMenuX = EncounterMenu.GetMenuRight() + MenuGap;
            KeepCursorReadable();
        }

        /// <summary>
        /// The list leaves before the chosen panel is selected: a panel that acts at once refreshes the last panel of the list, which must be the turn menu.
        /// </summary>
        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (EncounterMenu.RefreshChoices())
            {
                if (!HasChoices())
                {
                    RemoveFromPanelList(this);
                    Owner.EndKeys();
                    return;
                }

                KeepCursorReadable();
            }

            // A click on the turn menu leaves the list and picks the line of the turn menu.
            if (EncounterMenu.IsMenuPointed())
            {
                Owner.EndWheel();
                if (MouseHelper.InputLeftButtonPressed())
                {
                    RemoveFromPanelList(this);
                    EncounterMenu.DoUpdate(gameTime);
                    return;
                }
            }

            // The wheel opens over the turn menu, without this list between them.
            if (EncounterMenu.IsWheelAsked())
            {
                RemoveFromPanelList(this);
                EncounterMenu.OpenWheel();
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            ActionPanelOverworldEncounter.AddRanges(Encounter, Character, MapManager, OverworldEncounter.GetEncounterStrikeWeapon(Character));
            if (Owner.CancelPressed())
            {
                MapManager.sndCancel.Play();
                RemoveFromPanelList(this);
                EncounterMenu.OnSelect();
            }
            else
            {
                NavigateThroughShownChoices();
                if (IsShownChoiceConfirmed())
                {
                    ActionPanel SelectedChoice = ListNextChoice[ActionMenuCursor];
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(SelectedChoice);
                    MapManager.sndConfirm.Play();
                }
            }

            Owner.EndKeys();
        }

        public EncounterChoiceCard CreateCard()
        {
            return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.None, 0, Description);
        }

        public override string ToString()
        {
            return Title + " (" + ListNextChoice.Count + ") >";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            EncounterMenu.DrawTurn(g, this, "Up/Down and Enter, or click.    Escape or right click returns to the turn menu.");
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterGroup(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterMenu, Title, Description);
        }
    }
}
