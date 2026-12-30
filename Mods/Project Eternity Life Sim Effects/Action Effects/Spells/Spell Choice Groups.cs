using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lines of a menu whose options are made of two choices, as a trigger then an action: a line for each first choice opens those that go with it (CastChoiceText).
    public sealed class SpellChoiceGroups
    {
        private readonly List<string> ListGroupName;
        private readonly List<List<ActionPanel>> ListGroup;

        public SpellChoiceGroups()
        {
            ListGroupName = new List<string>();
            ListGroup = new List<List<ActionPanel>>();
        }

        public void Add(string GroupName, ActionPanel Line)
        {
            int GroupIndex = ListGroupName.IndexOf(GroupName);
            if (GroupIndex < 0)
            {
                GroupIndex = ListGroupName.Count;
                ListGroupName.Add(GroupName);
                ListGroup.Add(new List<ActionPanel>());
            }

            ListGroup[GroupIndex].Add(Line);
        }

        public List<ActionPanel> CreateEncounterLines(PlayerOverseer User, NavMapGameManager MapManager, OverworldEncounter Encounter, PlayerCharacter SpellUser)
        {
            List<ActionPanel> ListLine = new List<ActionPanel>();
            for (int G = 0; G < ListGroupName.Count; G++)
            {
                if (ListGroupName[G].Length == 0)
                {
                    ListLine.AddRange(ListGroup[G]);
                }
                else
                {
                    ListLine.Add(new ActionPanelOverworldEncounterChoiceGroup(User, MapManager, User.ActionHolder, Encounter, SpellUser, ListGroupName[G], ListGroup[G]));
                }
            }

            return ListLine;
        }

        public List<ActionPanel> CreateOutsideLines(PlayerOverseer User, NavMapGameManager MapManager)
        {
            List<ActionPanel> ListLine = new List<ActionPanel>();
            for (int G = 0; G < ListGroupName.Count; G++)
            {
                if (ListGroupName[G].Length == 0)
                {
                    ListLine.AddRange(ListGroup[G]);
                }
                else
                {
                    ListLine.Add(new ActionPanelExplorationChoiceGroup(User, MapManager, User.ActionHolder, ListGroupName[G], ListGroup[G]));
                }
            }

            return ListLine;
        }
    }
}
