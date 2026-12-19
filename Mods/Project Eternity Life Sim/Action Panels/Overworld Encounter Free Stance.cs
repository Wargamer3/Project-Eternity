using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldEncounterFreeStance : OverworldEncounterPanel
    {
        internal ActionPanelOverworldEncounterFreeStance(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterFreeStance", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            foreach (CharacterCapability EligibleStance in Encounter.GetFreeStances(Character))
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.FreeStance, EligibleStance));
            }
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.FreeStance));
            ActionMenuCursor = Math.Min(ActionMenuCursor, ListNextChoice.Count - 1);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Encounter.GetFreeStanceChooser() != Character || !Encounter.HasHostilePair())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                Encounter.ChooseFreeStance(Character, null);
                RemoveFromPanelList(this);
            }
            else if (!NavigateThroughNextChoices(MapManager.sndSelection))
            {
                ConfirmNextChoices(MapManager.sndConfirm);
            }
            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Choose a free stance at the start of your turn.";
            if (Encounter.GetInitiativeStanceChooser() == Character)
            {
                Prompt = "Choose a free stance before the first turn.";
            }
            TextHelper.DrawText(g, Prompt, new Vector2(40, 48), Color.LightGray);
            DrawNextChoice(g);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterFreeStance(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
