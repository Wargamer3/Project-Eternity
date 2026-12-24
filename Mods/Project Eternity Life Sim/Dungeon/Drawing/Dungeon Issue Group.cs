using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The same problem, all over a drawn floor.
    public sealed class DungeonIssueGroup
    {
        public readonly string Text;
        public readonly List<Point> ListCell;

        DungeonIssueGroup(string Text)
        {
            this.Text = Text;
            ListCell = new List<Point>();
        }

        public static List<DungeonIssueGroup> GetGroups(List<DungeonIssue> ListIssue)
        {
            List<DungeonIssueGroup> ListGroup = new List<DungeonIssueGroup>();
            Dictionary<string, DungeonIssueGroup> DicGroupByText = new Dictionary<string, DungeonIssueGroup>();
            foreach (DungeonIssue FloorIssue in ListIssue)
            {
                if (!DicGroupByText.ContainsKey(FloorIssue.Text))
                {
                    DungeonIssueGroup NewGroup = new DungeonIssueGroup(FloorIssue.Text);
                    DicGroupByText.Add(FloorIssue.Text, NewGroup);
                    ListGroup.Add(NewGroup);
                }

                DicGroupByText[FloorIssue.Text].ListCell.Add(FloorIssue.Cell);
            }

            return ListGroup;
        }
    }
}
