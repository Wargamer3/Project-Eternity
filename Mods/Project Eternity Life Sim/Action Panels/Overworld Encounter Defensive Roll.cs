using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldEncounterDefensiveRoll : OverworldEncounterPanel
    {
        private readonly DefensiveRollChoice Choice;

        internal ActionPanelOverworldEncounterDefensiveRoll(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterDefensiveRoll", Owner, MapManager, Panels, Encounter, Character)
        {
            Choice = Encounter.GetDefensiveRollChoice();
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime Time)
        {
            if (Choice != Encounter.GetDefensiveRollChoice())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Encounter.ChooseDefensiveRoll(Choice, false);
            }
            else if (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputDownPressed())
            {
                ActionMenuCursor = 1 - ActionMenuCursor;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                RemoveFromPanelList(this);
                Encounter.ChooseDefensiveRoll(Choice, ActionMenuCursor == 1);
            }
            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            string Trigger = Choice.Source.Name + " hits " + Character.Name + ".";
            if (Choice.RollKind == DefensiveRollKinds.Own)
            {
                Trigger = Character.Name + "'s attack misses " + Choice.Source.Name + ".";
            }
            else if (Choice.RollKind == DefensiveRollKinds.Save)
            {
                Trigger = Character.Name + " fails a save against " + Choice.Source.Name + ".";
            }
            Color DeclineColor = Color.Yellow;
            Color ReactionColor = Color.White;
            if (ActionMenuCursor == 1)
            {
                DeclineColor = Color.White;
                ReactionColor = Color.Yellow;
            }
            TextHelper.DrawText(Batch, Trigger, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(Batch, "Decline", new Vector2(40, 76), DeclineColor);
            TextHelper.DrawText(Batch, "Use " + Choice.ReactionName, new Vector2(40, 100), ReactionColor);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterDefensiveRoll(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
