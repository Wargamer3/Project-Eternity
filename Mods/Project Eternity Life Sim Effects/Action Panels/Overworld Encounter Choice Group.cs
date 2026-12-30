using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The first of two choices, as the trigger of a spell: selecting the line opens the second ones.
    public sealed class ActionPanelOverworldEncounterChoiceGroup : OverworldEncounterPanel
    {
        private readonly string GroupName;
        private readonly List<ActionPanel> ListLine;

        public ActionPanelOverworldEncounterChoiceGroup(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            string GroupName, List<ActionPanel> ListLine)
            : base("OverworldEncounterChoiceGroup", Owner, MapManager, Panels, Encounter, Character)
        {
            this.GroupName = GroupName;
            this.ListLine = ListLine;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Owner, MapManager, ListActionMenuChoice, Encounter, Character, GroupName, ListLine));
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
            return new ActionPanelOverworldEncounterChoiceGroup(Owner, MapManager, ListActionMenuChoice, Encounter, Character, GroupName, ListLine);
        }

        public override string ToString()
        {
            return GroupName;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
