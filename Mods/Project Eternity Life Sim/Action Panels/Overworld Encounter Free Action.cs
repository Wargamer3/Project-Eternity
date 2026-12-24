using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The stances and the actions the character can take for free as it rolls initiative, or the stances as its turn starts.
    public sealed class ActionPanelOverworldEncounterFreeAction : OverworldEncounterMenu
    {
        public ActionPanelOverworldEncounterFreeAction(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterFreeAction", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            ClearChoices();
            foreach (CharacterCapability EligibleStance in Encounter.GetFreeStances(Character))
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.FreeStance, EligibleStance));
            }

            foreach (CastableSpell FreeAction in Encounter.GetInitiativeActions(Character))
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterInitiativeAction(Owner, MapManager, ListActionMenuChoice, Encounter, Character, FreeAction));
            }

            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.DeclineFreeActions));
            KeepCursorReadable();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Encounter.GetFreeActionChooser() != Character || !Encounter.HasHostilePair())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                Encounter.DeclineFreeActions(Character);
                RemoveFromPanelList(this);
            }
            else
            {
                NavigateThroughShownChoices();
                ConfirmShownChoice();
            }
            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Choose a free stance at the start of your turn.";
            if (Encounter.GetInitiativeChooser() == Character)
            {
                Prompt = "Choose a free action before the first turn.";
            }
            TextHelper.DrawText(g, Prompt, new Vector2(40, 48), Color.LightGray);
            DrawShownChoices(g);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterFreeAction(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
