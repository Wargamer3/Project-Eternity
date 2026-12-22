using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Lists the ways to use one capability in an encounter. The effect that opens it supplies the panel behind each line.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterChoice : OverworldEncounterMenu
    {
        private readonly string Prompt;
        private readonly List<ActionPanel> ListChoice;

        public ActionPanelOverworldEncounterChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            string Prompt, List<ActionPanel> ListChoice)
            : base("OverworldEncounterChoice", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Prompt = Prompt;
            this.ListChoice = ListChoice;
        }

        public override void OnSelect()
        {
            ClearChoices();
            foreach (ActionPanel AvailableChoice in ListChoice)
            {
                AddChoiceToCurrentPanel(AvailableChoice);
            }

            KeepCursorReadable();
        }

        /// <summary>
        /// The list leaves before the chosen panel is selected: a panel that acts at once refreshes the last panel of the list, which must be the encounter menu.
        /// </summary>
        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().OnSelect();
                }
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

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterChoice(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Prompt, ListChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Prompt, new Vector2(40, 48), Color.LightGray);
            DrawShownChoices(g);
        }
    }
}
