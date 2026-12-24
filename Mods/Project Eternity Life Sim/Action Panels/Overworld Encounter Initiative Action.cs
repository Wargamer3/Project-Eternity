using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the actions the character can use for free as it rolls initiative, with one of its options.
    public sealed class ActionPanelOverworldEncounterInitiativeAction : OverworldEncounterPanel
    {
        private readonly CastableSpell FreeAction;

        public ActionPanelOverworldEncounterInitiativeAction(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CastableSpell FreeAction)
            : base("OverworldEncounterInitiativeAction", Owner, MapManager, Panels, Encounter, Character)
        {
            this.FreeAction = FreeAction;
        }

        public override void OnSelect()
        {
            Encounter.UseInitiativeAction(Character, FreeAction);
            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterInitiativeAction(Owner, MapManager, ListActionMenuChoice, Encounter, Character, FreeAction);
        }

        public override string ToString()
        {
            string ActionText = FreeAction.CastSpell.Name;
            if (FreeAction.Choice.Length > 0)
            {
                ActionText += " (" + FreeAction.Choice + ")";
            }

            if (FreeAction.InitiativeTarget != null)
            {
                ActionText += ": " + FreeAction.InitiativeTarget.Name;
            }

            return ActionText;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
