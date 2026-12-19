using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldEncounterDecision : OverworldEncounterPanel
    {
        private readonly EncounterDecision Decision;

        internal ActionPanelOverworldEncounterDecision(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterDecision", Owner, MapManager, Panels, Encounter, Character)
        {
            Decision = Encounter.GetEncounterDecision();
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime Time)
        {
            if (Decision != Encounter.GetEncounterDecision())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Encounter.CompleteEncounterDecision(Decision, false);
            }
            else if (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputDownPressed())
            {
                ActionMenuCursor = 1 - ActionMenuCursor;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                RemoveFromPanelList(this);
                Encounter.CompleteEncounterDecision(Decision, ActionMenuCursor == 0);
            }
            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            Color AcceptColor = Color.Yellow;
            Color DeclineColor = Color.White;
            if (ActionMenuCursor == 1)
            {
                AcceptColor = Color.White;
                DeclineColor = Color.Yellow;
            }
            TextHelper.DrawText(Batch, Decision.Prompt, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(Batch, Decision.AcceptLabel, new Vector2(40, 76), AcceptColor);
            TextHelper.DrawText(Batch, Decision.DeclineLabel, new Vector2(40, 100), DeclineColor);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterDecision(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
