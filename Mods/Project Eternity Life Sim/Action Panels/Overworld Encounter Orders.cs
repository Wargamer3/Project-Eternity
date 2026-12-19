using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Lists the combatants of the player in the fight, each with its posture, to give it orders.
    /// In real time the fight stands still while the panel is open, and the pause key or Cancel resumes it.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterOrders : OverworldEncounterPanel
    {
        public ActionPanelOverworldEncounterOrders(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterOrders", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            foreach (PlayerCharacter Ally in GetOrderedAllies())
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderMenu(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally));
            }

            if (ActionMenuCursor >= ListNextChoice.Count)
            {
                ActionMenuCursor = 0;
            }
        }

        // The character of the panel, then the characters assigned to the player, while they stand in the fight.
        private List<PlayerCharacter> GetOrderedAllies()
        {
            List<PlayerCharacter> ListAlly = new List<PlayerCharacter>();
            ListAlly.Add(Character);
            if (Owner.Session == null)
            {
                return ListAlly;
            }

            foreach (PlayerCharacter AssignedCharacter in Owner.Session.Assigned)
            {
                if (AssignedCharacter != Character && AssignedCharacter.CurrentHP > 0 && Encounter.Fight.Bodies.Contains(AssignedCharacter))
                {
                    ListAlly.Add(AssignedCharacter);
                }
            }

            return ListAlly;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Encounter.RealTime && !Encounter.IsPausedForOrders())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.PausePressed() || Owner.CancelPressed())
            {
                Encounter.ResumeFromOrders();
                RemoveFromPanelList(this);
            }
            else if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Header = "Orders";
            string Hint = "Escape returns";
            if (Encounter.RealTime)
            {
                Header = "Paused    Round " + Encounter.Fight.Round;
                Hint = "P or Escape resumes";
            }

            TextHelper.DrawText(g, Header, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, Hint, new Vector2(40, 76), Color.LightGray);
            DrawNextChoice(g);
        }

        public override string ToString()
        {
            return "Orders";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterOrders(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
