using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The first player's edits of the world for the Remote Control, those made by hand in the world editor and those the commands made.
    public static class RemoteHistoryCommands
    {
        // Oldest first. The mark is where the world is now: the edits after it can be redone.
        public static string GetHistory(NavMapGameManager Manager)
        {
            WorldEditHistory History = RemoteQuery.GetPlayer(Manager).GetWorldEditHistory();
            StringBuilder Report = new StringBuilder();
            for (int E = 0; E < History.GetCount(); E++)
            {
                if (E == History.Position)
                {
                    Report.AppendLine("-- now --");
                }

                Report.AppendLine(History.GetLabel(E));
            }

            if (History.Position == History.GetCount())
            {
                Report.AppendLine("-- now --");
            }

            return Report.ToString();
        }

        public static string Step(NavMapGameManager Manager, bool Forward)
        {
            return RemoteQuery.GetPlayer(Manager).GetWorldEditHistory().Step(Forward);
        }
    }
}
