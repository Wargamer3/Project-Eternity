using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What each town thinks of the household, then the other groups that have an opinion of it.
    public class ActionPanelCityReputation : ActionPanelScrollingMenu
    {
        public ActionPanelCityReputation(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("CityReputation", Owner, MapManager, ListActionMenuChoice)
        {
        }

        public override void OnSelect()
        {
            ClearChoices();
            foreach (TownRecord ActiveTown in TownLife.Book.Towns)
            {
                AddLine(ActiveTown.Name, ActiveTown.Reputation);
            }

            foreach (ReputationGroup ActiveGroup in TownLife.Book.Reputations.ListGroup)
            {
                if (ActiveGroup.Score.Points != 0)
                {
                    AddLine(ActiveGroup.Name, ActiveGroup.Score);
                }
            }
        }

        private void AddLine(string GroupName, ReputationScore Score)
        {
            AddChoiceToCurrentPanel(new ActionPanelCityLine(Owner, MapManager, ListActionMenuChoice, GroupName + ": " + Score.GetLabel()));
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityReputation(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Reputation >";
        }
    }
}
