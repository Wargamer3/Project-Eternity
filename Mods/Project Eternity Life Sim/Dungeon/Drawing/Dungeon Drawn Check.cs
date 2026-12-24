using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What keeps people out of a drawn dungeon until it is mended, floor by floor.
    public static class DungeonDrawnCheck
    {
        public static bool IsReady(DungeonRun Run)
        {
            for (int F = 0; F < Run.Drawing.ListFloor.Count; F++)
            {
                if (FindIssues(Run.Drawing, F, new DungeonDrawnSurvey(Run.Drawing.ListFloor[F])).Count > 0)
                {
                    return false;
                }
            }

            return true;
        }

        public static List<DungeonIssue> FindIssues(DungeonDrawing Drawing, int FloorIndex, DungeonDrawnSurvey Survey)
        {
            List<DungeonIssue> ListIssue = new List<DungeonIssue>();
            CheckStairs(Drawing.ListFloor[FloorIndex], FloorIndex == Drawing.ListFloor.Count - 1, ListIssue);
            ListIssue.AddRange(Survey.ListIssue);
            return ListIssue;
        }

        static void CheckStairs(DungeonDrawnFloor Drawn, bool IsLastFloor, List<DungeonIssue> ListIssue)
        {
            if (Drawn.ListRoomTheme.Count == 0)
            {
                ListIssue.Add(new DungeonIssue("Draw a room first", Point.Zero));
                return;
            }

            if (!Drawn.HasMark(DungeonDrawnMark.Kinds.StairsUp))
            {
                ListIssue.Add(new DungeonIssue("No stairs up", Point.Zero));
            }

            if (!IsLastFloor && !Drawn.HasMark(DungeonDrawnMark.Kinds.StairsDown))
            {
                ListIssue.Add(new DungeonIssue("No stairs down to the next floor", Point.Zero));
            }

            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                if (IsLastFloor && FloorMark.Kind == DungeonDrawnMark.Kinds.StairsDown)
                {
                    ListIssue.Add(new DungeonIssue("No floor below these stairs", FloorMark.Cell));
                }
            }
        }
    }
}
